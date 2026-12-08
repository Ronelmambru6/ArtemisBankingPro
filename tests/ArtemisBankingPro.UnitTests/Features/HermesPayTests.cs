using System.Security.Cryptography;
using System.Text;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Dtos.HermesPay;
using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Application.Exceptions;
using ArtemisBankingPro.Core.Application.Features.HermesPay.Commands;
using ArtemisBankingPro.Core.Application.Features.HermesPay.Queries;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Mappings;
using ArtemisBankingPro.Core.Domain.Enums;
using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ArtemisBankingPro.UnitTests.Features;

public class HermesPayTests
{
    private const string CommerceUserId = "comercio-1";
    private const string CardNumber = "1589963258467598";

    private readonly Mock<IHermesPayRepository> _repository = new();
    private readonly Mock<IUserService> _users = new();
    private readonly Mock<IEmailService> _email = new();
    private readonly IMapper _mapper =
        new MapperConfiguration(cfg => cfg.AddProfile<HermesPayMappingProfile>()).CreateMapper();

    private static string Hash(string cvc) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(cvc)));

    private static HermesCommerceDto Commerce(bool active = true, string? userId = CommerceUserId) => new()
    {
        Id = 5, Name = "Tienda Demo", Email = "tienda@demo.com", IsActive = active, UserId = userId
    };

    private static HermesCardDto Card(CreditCardStatus status = CreditCardStatus.Active, DateTime? expiration = null) => new()
    {
        Id = 9, Number = CardNumber, CvcHash = Hash("859"), UserId = "cliente-1", CreditLimit = 500m, Debt = 300m,
        ExpirationDate = expiration ?? new DateTime(DateTime.Now.Year + 2, 2, 10), Status = status
    };

    private ProcessPaymentCommand Command(
        string cvc = "859", decimal amount = 100m, int? month = null, int? year = null, bool admin = true, int commerceId = 5) =>
        new(CardNumber, (month ?? Card().ExpirationDate.Month).ToString("00"),
            (year ?? Card().ExpirationDate.Year).ToString(), cvc, amount)
        {
            CommerceId = commerceId, UserId = admin ? "admin-1" : CommerceUserId, IsAdministrator = admin
        };

    private ProcessPaymentCommandHandler Handler() =>
        new(_repository.Object, _users.Object, _email.Object, NullLogger<ProcessPaymentCommandHandler>.Instance);

    private void SetupHappyPath(HermesCardDto? card = null)
    {
        _repository.Setup(r => r.GetCommerceByIdAsync(5)).ReturnsAsync(Commerce());
        _repository.Setup(r => r.GetCommerceByUserIdAsync(CommerceUserId)).ReturnsAsync(Commerce());
        _repository.Setup(r => r.GetActivePrincipalAccountAsync(CommerceUserId))
            .ReturnsAsync(new HermesAccountDto { Id = 3, Number = "123456789", UserId = CommerceUserId });
        _repository.Setup(r => r.GetCardByNumberAsync(CardNumber)).ReturnsAsync(card ?? Card());
        _repository.Setup(r => r.ProcessPaymentAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<decimal>(),
            It.IsAny<string>(), It.IsAny<DateTime>())).ReturnsAsync(HermesPaymentOutcome.Approved);
        _users.Setup(u => u.GetByIdAsync("cliente-1")).ReturnsAsync(new UserDto
        {
            Id = "cliente-1", FirstName = "María", LastName = "Gómez", Email = "maria@demo.com"
        });
    }

    // ---------------- Validaciones del body ----------------

    [Fact]
    public void Pago_CamposRequeridos_SonRechazados()
    {
        var result = new ProcessPaymentCommandValidator().Validate(new ProcessPaymentCommand(null, null, null, null, null));

        var messages = result.Errors.Select(e => e.ErrorMessage).ToList();
        Assert.Contains("El número de tarjeta es requerido.", messages);
        Assert.Contains("El mes de expiración es requerido.", messages);
        Assert.Contains("El año de expiración es requerido.", messages);
        Assert.Contains("El CVC es requerido.", messages);
        Assert.Contains("El monto de la transacción es requerido.", messages);
    }

    [Theory]
    [InlineData("123", "02", "2028", "859", 10, false)]       // tarjeta de 3 dígitos
    [InlineData("158996325846759A", "02", "2028", "859", 10, false)]
    [InlineData(CardNumber, "13", "2028", "859", 10, false)]  // mes inválido
    [InlineData(CardNumber, "00", "2028", "859", 10, false)]
    [InlineData(CardNumber, "02", "2028", "85", 10, false)]   // CVC de 2 dígitos
    [InlineData(CardNumber, "02", "2028", "859", 0, false)]   // monto cero
    [InlineData(CardNumber, "02", "2028", "859", -5, false)]
    [InlineData(CardNumber, "02", "2028", "859", 689.25, true)]
    [InlineData(CardNumber, "12", "28", "859", 1, true)]
    public void Pago_FormatoDeCampos(string card, string month, string year, string cvc, double amount, bool valid) =>
        Assert.Equal(valid, new ProcessPaymentCommandValidator()
            .Validate(new ProcessPaymentCommand(card, month, year, cvc, (decimal)amount)).IsValid);

    [Theory]
    [InlineData(0, 20, false)]
    [InlineData(1, 0, false)]
    [InlineData(1, 21, false)]
    [InlineData(1, 20, true)]
    public void Listado_PaginacionInvalida_EsRechazada(int page, int pageSize, bool valid) =>
        Assert.Equal(valid, new GetCommerceTransactionsQueryValidator()
            .Validate(new GetCommerceTransactionsQuery(5, page, pageSize)).IsValid);

    // ---------------- Reglas de acceso por rol ----------------

    [Fact]
    public async Task Pago_ComercioInexistente_Es404()
    {
        _repository.Setup(r => r.GetCommerceByIdAsync(99)).ReturnsAsync((HermesCommerceDto?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => Handler().Handle(Command(commerceId: 99), default));
    }

    [Fact]
    public async Task Pago_UsuarioComercioSinComercioAsociado_Es403()
    {
        _repository.Setup(r => r.GetCommerceByUserIdAsync(CommerceUserId)).ReturnsAsync((HermesCommerceDto?)null);

        await Assert.ThrowsAsync<ForbiddenException>(() => Handler().Handle(Command(admin: false), default));
    }

    [Fact]
    public async Task Pago_RolComercio_IgnoraElCommerceIdDeLaUrl()
    {
        SetupHappyPath();

        await Handler().Handle(Command(admin: false, commerceId: 999), default);

        _repository.Verify(r => r.GetCommerceByIdAsync(It.IsAny<int>()), Times.Never);
        _repository.Verify(r => r.ProcessPaymentAsync(9, 5, 3, 100m, CommerceUserId, It.IsAny<DateTime>()), Times.Once);
    }

    [Fact]
    public async Task Pago_ComercioInactivo_Es400()
    {
        SetupHappyPath();
        _repository.Setup(r => r.GetCommerceByIdAsync(5)).ReturnsAsync(Commerce(active: false));

        var ex = await Assert.ThrowsAsync<BusinessException>(() => Handler().Handle(Command(), default));
        Assert.Equal("El comercio se encuentra inactivo.", ex.Message);
    }

    [Fact]
    public async Task Pago_ComercioSinUsuario_Es400()
    {
        SetupHappyPath();
        _repository.Setup(r => r.GetCommerceByIdAsync(5)).ReturnsAsync(Commerce(userId: null));

        var ex = await Assert.ThrowsAsync<BusinessException>(() => Handler().Handle(Command(), default));
        Assert.Equal(ProcessPaymentCommandHandler.CommerceWithoutUserMessage, ex.Message);
    }

    [Fact]
    public async Task Pago_SinCuentaPrincipalActiva_Es400()
    {
        SetupHappyPath();
        _repository.Setup(r => r.GetActivePrincipalAccountAsync(CommerceUserId)).ReturnsAsync((HermesAccountDto?)null);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => Handler().Handle(Command(), default));
        Assert.Equal(ProcessPaymentCommandHandler.CommerceWithoutAccountMessage, ex.Message);
    }

    // ---------------- Validación de la tarjeta ----------------

    [Fact]
    public async Task Pago_TarjetaInexistente_Es400()
    {
        SetupHappyPath();
        _repository.Setup(r => r.GetCardByNumberAsync(CardNumber)).ReturnsAsync((HermesCardDto?)null);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => Handler().Handle(Command(), default));
        Assert.Equal(ProcessPaymentCommandHandler.InvalidCardMessage, ex.Message);
    }

    [Fact]
    public async Task Pago_CvcIncorrecto_Es400_YNoProcesa()
    {
        SetupHappyPath();

        await Assert.ThrowsAsync<BusinessException>(() => Handler().Handle(Command(cvc: "000"), default));

        _repository.Verify(r => r.ProcessPaymentAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<decimal>(),
            It.IsAny<string>(), It.IsAny<DateTime>()), Times.Never);
    }

    [Fact]
    public async Task Pago_FechaDeExpiracionNoCoincide_Es400()
    {
        SetupHappyPath();

        await Assert.ThrowsAsync<BusinessException>(() => Handler().Handle(Command(month: 7), default));
    }

    [Fact]
    public async Task Pago_TarjetaCancelada_Es400()
    {
        SetupHappyPath(Card(CreditCardStatus.Cancelled));

        var ex = await Assert.ThrowsAsync<BusinessException>(() => Handler().Handle(Command(), default));
        Assert.Equal(ProcessPaymentCommandHandler.CardInactiveMessage, ex.Message);
    }

    [Fact]
    public async Task Pago_TarjetaVencida_Es400()
    {
        var expired = Card(expiration: new DateTime(2020, 3, 10));
        SetupHappyPath(expired);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => Handler().Handle(Command(month: 3, year: 2020), default));
        Assert.Equal(ProcessPaymentCommandHandler.CardExpiredMessage, ex.Message);
    }

    // ---------------- Procesamiento ----------------

    [Fact]
    public async Task Pago_CreditoInsuficiente_Es400ConMensajeDelDocumento()
    {
        SetupHappyPath();
        _repository.Setup(r => r.ProcessPaymentAsync(9, 5, 3, 201m, "admin-1", It.IsAny<DateTime>()))
            .ReturnsAsync(HermesPaymentOutcome.InsufficientCredit);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => Handler().Handle(Command(amount: 201m), default));

        Assert.Equal("El monto de la transacción excede el crédito disponible de la tarjeta.", ex.Message);
        _email.Verify(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Pago_Aprobado_EnviaCorreoAlClienteYAlComercio()
    {
        SetupHappyPath();
        var sent = new List<EmailRequestDto>();
        _email.Setup(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>()))
            .Callback<EmailRequestDto, CancellationToken>((r, _) => sent.Add(r)).Returns(Task.CompletedTask);

        await Handler().Handle(Command(amount: 689.25m), default);

        Assert.Equal(2, sent.Count);
        Assert.Contains(sent, m => m.To == "maria@demo.com" && m.Subject == "Consumo realizado con la tarjeta 7598"
                                   && m.Body.Contains("Tienda Demo") && m.Body.Contains("689.25"));
        Assert.Contains(sent, m => m.To == "tienda@demo.com" && m.Subject == "Pago recibido a través de tarjeta 7598");
    }

    [Fact]
    public async Task Pago_Aprobado_FalloDeCorreoNoRevierteElPago()
    {
        SetupHappyPath();
        _email.Setup(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SMTP caído"));

        var exception = await Record.ExceptionAsync(() => Handler().Handle(Command(), default));

        Assert.Null(exception);
        _repository.Verify(r => r.ProcessPaymentAsync(9, 5, 3, 100m, "admin-1", It.IsAny<DateTime>()), Times.Once);
        _email.Verify(e => e.SendAsync(It.IsAny<EmailRequestDto>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    // ---------------- Listado ----------------

    [Fact]
    public async Task Listado_Administrador_UsaElCommerceIdDeLaUrl_YMapeaLaRespuesta()
    {
        _repository.Setup(r => r.GetCommerceByIdAsync(5)).ReturnsAsync(Commerce());
        _repository.Setup(r => r.GetReceivedPaymentsAsync(CommerceUserId, 1, 20)).ReturnsAsync(new PagedResultDto<HermesTransactionDto>
        {
            Page = 1, PageSize = 20, TotalRecords = 2,
            Data =
            [
                new HermesTransactionDto { Id = 100, CreatedAt = new DateTime(2026, 7, 1, 15, 40, 0), Amount = 2500m, Origin = "1234", Status = TransactionStatus.Approved },
                new HermesTransactionDto { Id = 101, CreatedAt = new DateTime(2026, 6, 30, 11, 20, 0), Amount = 850m, Origin = "5678", Status = TransactionStatus.Approved }
            ]
        });
        var handler = new GetCommerceTransactionsQueryHandler(_repository.Object, _mapper);

        var result = await handler.Handle(new GetCommerceTransactionsQuery(5) { UserId = "admin-1", IsAdministrator = true }, default);

        Assert.Equal(5, result.CommerceId);
        Assert.Equal("Tienda Demo", result.CommerceName);
        Assert.Equal(2, result.TotalRecords);
        Assert.Equal(1, result.TotalPages);
        Assert.Equal("100", result.Data[0].Id);
        Assert.Equal("1234", result.Data[0].CardLastFourDigits);
        Assert.Equal("APROBADO", result.Data[0].Status);
    }

    [Fact]
    public async Task Listado_RolComercio_IgnoraLaUrl_YComercioInactivoSeRechaza()
    {
        _repository.Setup(r => r.GetCommerceByUserIdAsync(CommerceUserId)).ReturnsAsync(Commerce(active: false));
        var handler = new GetCommerceTransactionsQueryHandler(_repository.Object, _mapper);

        await Assert.ThrowsAsync<BusinessException>(() =>
            handler.Handle(new GetCommerceTransactionsQuery(999) { UserId = CommerceUserId, IsAdministrator = false }, default));

        _repository.Verify(r => r.GetCommerceByIdAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Listado_ComercioInexistente_Es404()
    {
        _repository.Setup(r => r.GetCommerceByIdAsync(99)).ReturnsAsync((HermesCommerceDto?)null);
        var handler = new GetCommerceTransactionsQueryHandler(_repository.Object, _mapper);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetCommerceTransactionsQuery(99) { UserId = "admin-1", IsAdministrator = true }, default));
    }
}
