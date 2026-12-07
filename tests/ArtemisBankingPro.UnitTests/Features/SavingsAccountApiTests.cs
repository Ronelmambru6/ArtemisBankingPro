using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Exceptions;
using ArtemisBankingPro.Core.Application.Features.SavingsAccounts.Commands;
using ArtemisBankingPro.Core.Application.Features.SavingsAccounts.Queries;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Mappings;
using ArtemisBankingPro.Core.Application.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.UnitTests.TestUtils;
using AutoMapper;
using Moq;

namespace ArtemisBankingPro.UnitTests.Features;

public class SavingsAccountApiTests
{
    private readonly Mock<IAdminSavingsAccountService> _service = new();
    private readonly Mock<IUserService> _users = new();
    private readonly IMapper _mapper =
        new MapperConfiguration(cfg => cfg.AddProfile<ApiCardsAndAccountsMappingProfile>()).CreateMapper();

    private static SavingsAccountDto Account(AccountType type = AccountType.Principal) => new()
    {
        Id = 1, Number = "123456789", UserId = "20", ClientName = "María Gómez", Balance = 17_500m,
        Type = type, Status = SavingsAccountStatus.Active, CreatedAt = new DateTime(2026, 7, 1, 10, 30, 0)
    };

    [Theory]
    [InlineData(0, 20, null, null)]
    [InlineData(1, 21, null, null)]
    [InlineData(1, 20, "otra", null)]
    [InlineData(1, 20, null, "otra")]
    public void Listado_ParametrosInvalidos_SonRechazados(int page, int pageSize, string? status, string? type) =>
        Assert.False(new GetSavingsAccountsQueryValidator().Validate(new GetSavingsAccountsQuery(page, pageSize, null, status, type)).IsValid);

    [Fact]
    public void Listado_ValoresPermitidos_SonValidos() =>
        Assert.True(new GetSavingsAccountsQueryValidator()
            .Validate(new GetSavingsAccountsQuery(1, 20, "001", "Activa", "SECUNDARIA")).IsValid);

    [Fact]
    public void Asignar_BalanceNegativoOCamposFaltantes_SonRechazados()
    {
        var validator = new AssignSavingsAccountCommandValidator();

        Assert.False(validator.Validate(new AssignSavingsAccountCommand(null, 0m)).IsValid);
        Assert.False(validator.Validate(new AssignSavingsAccountCommand("20", null)).IsValid);
        Assert.False(validator.Validate(new AssignSavingsAccountCommand("20", -1m)).IsValid);
        Assert.True(validator.Validate(new AssignSavingsAccountCommand("20", 0m)).IsValid);
    }

    [Fact]
    public async Task Listado_IncluyeLaCedulaDelCliente()
    {
        var user = TestData.User("20");
        user.Identification = "00187654321";
        _users.Setup(u => u.GetByIdAsync("20")).ReturnsAsync(user);
        _service.Setup(s => s.SearchAsync(It.IsAny<SavingsAccountSearchDto>(), 1, 20)).ReturnsAsync(
            OperationResultDto<PagedResultDto<SavingsAccountDto>>.Ok(
                new PagedResultDto<SavingsAccountDto> { Page = 1, PageSize = 20, TotalRecords = 1, Data = [Account()] }));

        var page = await new GetSavingsAccountsQueryHandler(_service.Object, _users.Object, _mapper)
            .Handle(new GetSavingsAccountsQuery(), CancellationToken.None);

        var account = Assert.Single(page.Data);
        Assert.Equal("123456789", account.AccountNumber);
        Assert.Equal("00187654321", account.Identification);
        Assert.Equal("Principal", account.Type);
        Assert.Equal("Activa", account.Status);
        Assert.Equal("María Gómez", account.ClientFullName);
    }

    [Fact]
    public async Task Listado_FiltrosSeTraducenAlServicio()
    {
        _service.Setup(s => s.SearchAsync(It.IsAny<SavingsAccountSearchDto>(), 1, 5)).ReturnsAsync(
            OperationResultDto<PagedResultDto<SavingsAccountDto>>.Ok(new PagedResultDto<SavingsAccountDto>()));

        await new GetSavingsAccountsQueryHandler(_service.Object, _users.Object, _mapper)
            .Handle(new GetSavingsAccountsQuery(1, 5, "001", "todas", "secundaria"), CancellationToken.None);

        _service.Verify(s => s.SearchAsync(It.Is<SavingsAccountSearchDto>(x =>
            x.Status == "Todas" && x.Type == "Secundaria" && x.Identification == "001"), 1, 5), Times.Once);
    }

    [Fact]
    public async Task Transacciones_MuestranTipoYEstadoSegunElDocumento()
    {
        _service.Setup(s => s.GetTransactionsPageAsync("123456789", 1, 20)).ReturnsAsync(
            OperationResultDto<SavingsAccountTransactionsDto>.Ok(new SavingsAccountTransactionsDto
            {
                Account = Account(),
                Transactions = new PagedResultDto<AccountTransactionDto>
                {
                    Page = 1, PageSize = 20, TotalRecords = 2,
                    Data =
                    [
                        new AccountTransactionDto { Id = 101, Amount = 1_500m, Type = TransactionType.Debit, Origin = "123456789", Beneficiary = "987654321", Status = TransactionStatus.Approved },
                        new AccountTransactionDto { Id = 100, Amount = 5_000m, Type = TransactionType.Credit, Origin = "DEPÓSITO", Beneficiary = "123456789", Status = TransactionStatus.Rejected }
                    ]
                }
            }));

        var result = await new GetAccountTransactionsQueryHandler(_service.Object, _mapper)
            .Handle(new GetAccountTransactionsQuery("123456789"), CancellationToken.None);

        Assert.Equal("123456789", result.AccountNumber);
        Assert.Equal(17_500m, result.Balance);
        Assert.Equal(2, result.Transactions.TotalRecords);
        Assert.Equal("DÉBITO", result.Transactions.Data[0].TransactionType);
        Assert.Equal("APROBADA", result.Transactions.Data[0].Status);
        Assert.Equal("CRÉDITO", result.Transactions.Data[1].TransactionType);
        Assert.Equal("RECHAZADA", result.Transactions.Data[1].Status);
    }

    [Fact]
    public async Task Transacciones_CuentaInexistente_Responde404()
    {
        _service.Setup(s => s.GetTransactionsPageAsync("000", 1, 20)).ReturnsAsync(
            OperationResultDto<SavingsAccountTransactionsDto>.Fail(AdminSavingsAccountService.AccountNotFoundMessage));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            new GetAccountTransactionsQueryHandler(_service.Object, _mapper)
                .Handle(new GetAccountTransactionsQuery("000"), CancellationToken.None));
    }

    [Fact]
    public async Task Asignar_DevuelveCuentaSecundariaYUsaAlAdministradorAutenticado()
    {
        _service.Setup(s => s.AssignSecondaryForApiAsync("20", 5_000m, "admin-1"))
            .ReturnsAsync(OperationResultDto<SavingsAccountDto>.Ok(Account(AccountType.Secondary)));

        var account = await new AssignSavingsAccountCommandHandler(_service.Object, _mapper)
            .Handle(new AssignSavingsAccountCommand("20", 5_000m) { AdminId = "admin-1" }, CancellationToken.None);

        Assert.Equal("Secundaria", account.Type);
        Assert.Null(account.Identification);
    }

    [Fact]
    public async Task Asignar_ClienteInexistente_Responde404()
    {
        _service.Setup(s => s.AssignSecondaryForApiAsync(It.IsAny<string?>(), It.IsAny<decimal?>(), It.IsAny<string>()))
            .ReturnsAsync(OperationResultDto<SavingsAccountDto>.Fail(AdminSavingsAccountService.ClientNotFoundMessage));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            new AssignSavingsAccountCommandHandler(_service.Object, _mapper)
                .Handle(new AssignSavingsAccountCommand("x", 0m) { AdminId = "a" }, CancellationToken.None));
    }

    [Fact]
    public async Task Cancelar_CuentaPrincipal_Responde400ConElMensajeDelDocumento()
    {
        _service.Setup(s => s.CancelByNumberAsync("123456789", "admin-1"))
            .ReturnsAsync(OperationResultDto.Fail(AdminSavingsAccountService.PrincipalCannotBeCancelledMessage));

        var ex = await Assert.ThrowsAsync<BusinessException>(() =>
            new CancelSavingsAccountCommandHandler(_service.Object)
                .Handle(new CancelSavingsAccountCommand("123456789") { AdminId = "admin-1" }, CancellationToken.None));

        Assert.Equal("Las cuentas principales no pueden ser canceladas.", ex.Message);
    }

    [Fact]
    public async Task Cancelar_CuentaInexistente_Responde404()
    {
        _service.Setup(s => s.CancelByNumberAsync("000", "a"))
            .ReturnsAsync(OperationResultDto.Fail(AdminSavingsAccountService.AccountNotFoundMessage));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            new CancelSavingsAccountCommandHandler(_service.Object)
                .Handle(new CancelSavingsAccountCommand("000") { AdminId = "a" }, CancellationToken.None));
    }
}
