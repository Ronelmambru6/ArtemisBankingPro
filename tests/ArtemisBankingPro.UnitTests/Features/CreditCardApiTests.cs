using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.CreditCard;
using ArtemisBankingPro.Core.Application.Exceptions;
using ArtemisBankingPro.Core.Application.Features.CreditCards.Commands;
using ArtemisBankingPro.Core.Application.Features.CreditCards.Queries;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Mappings;
using ArtemisBankingPro.Core.Application.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using AutoMapper;
using Moq;

namespace ArtemisBankingPro.UnitTests.Features;

public class CreditCardApiTests
{
    private readonly Mock<IAdminCreditCardService> _service = new();
    private readonly IMapper _mapper =
        new MapperConfiguration(cfg => cfg.AddProfile<ApiCardsAndAccountsMappingProfile>()).CreateMapper();

    private static CreditCardListItemDto Card(decimal limit = 50_000m, decimal debt = 15_000m) => new()
    {
        Id = 1, UserId = "20", ClientName = "María Gómez", LastFourDigits = "1234", CreditLimit = limit, Debt = debt,
        ExpirationDate = new DateTime(2029, 3, 10), Status = CreditCardStatus.Active, CreatedAt = new DateTime(2026, 7, 1, 10, 30, 0)
    };

    // ---------------- Validaciones ----------------

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 21)]
    public void Listado_PaginaOTamanoInvalido_EsRechazado(int page, int pageSize)
    {
        var result = new GetCreditCardsQueryValidator().Validate(new GetCreditCardsQuery(page, pageSize));
        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("activa", true)]
    [InlineData("CANCELADA", true)]
    [InlineData("todas", true)]
    [InlineData(null, true)]
    [InlineData("otra", false)]
    public void Listado_SoloAceptaLosEstadosDelDocumento(string? status, bool valid) =>
        Assert.Equal(valid, new GetCreditCardsQueryValidator().Validate(new GetCreditCardsQuery(1, 20, status)).IsValid);

    [Fact]
    public void Asignar_CamposObligatoriosYLimiteMayorQueCero()
    {
        var validator = new AssignCreditCardCommandValidator();

        Assert.False(validator.Validate(new AssignCreditCardCommand(null, 100m)).IsValid);
        Assert.False(validator.Validate(new AssignCreditCardCommand("20", null)).IsValid);
        Assert.False(validator.Validate(new AssignCreditCardCommand("20", 0m)).IsValid);
        Assert.True(validator.Validate(new AssignCreditCardCommand("20", 50_000m)).IsValid);
    }

    [Fact]
    public void EditarLimite_EsObligatorioYMayorQueCero()
    {
        var validator = new UpdateCreditCardLimitCommandValidator();

        Assert.False(validator.Validate(new UpdateCreditCardLimitCommand(null)).IsValid);
        Assert.False(validator.Validate(new UpdateCreditCardLimitCommand(0m)).IsValid);
        Assert.True(validator.Validate(new UpdateCreditCardLimitCommand(75_000m)).IsValid);
    }

    // ---------------- Listado ----------------

    [Fact]
    public async Task Listado_SinEstado_EnviaNullYMapeaLaRespuestaConNumeroEnmascarado()
    {
        _service.Setup(s => s.SearchAsync(It.IsAny<CreditCardSearchDto>(), 1, 20)).ReturnsAsync(
            OperationResultDto<PagedResultDto<CreditCardListItemDto>>.Ok(
                new PagedResultDto<CreditCardListItemDto> { Page = 1, PageSize = 20, TotalRecords = 1, Data = [Card()] }));

        var page = await new GetCreditCardsQueryHandler(_service.Object, _mapper)
            .Handle(new GetCreditCardsQuery(), CancellationToken.None);

        _service.Verify(s => s.SearchAsync(It.Is<CreditCardSearchDto>(x => x.Status == null && x.Identification == null), 1, 20), Times.Once);
        var card = Assert.Single(page.Data);
        Assert.Equal("1", card.Id);
        Assert.Equal("************1234", card.MaskedCardNumber);
        Assert.Equal("1234", card.LastFourDigits);
        Assert.Equal("20", card.ClientId);
        Assert.Equal(35_000m, card.AvailableCredit);
        Assert.Equal(15_000m, card.CurrentDebt);
        Assert.Equal("03/29", card.ExpirationDate);
        Assert.Equal("Activa", card.Status);
    }

    [Fact]
    public async Task Listado_EstadoCancelada_SeTraduceAlFiltroDelServicio()
    {
        _service.Setup(s => s.SearchAsync(It.IsAny<CreditCardSearchDto>(), 2, 10)).ReturnsAsync(
            OperationResultDto<PagedResultDto<CreditCardListItemDto>>.Ok(new PagedResultDto<CreditCardListItemDto>()));

        await new GetCreditCardsQueryHandler(_service.Object, _mapper)
            .Handle(new GetCreditCardsQuery(2, 10, "cancelada", "00112345678"), CancellationToken.None);

        _service.Verify(s => s.SearchAsync(It.Is<CreditCardSearchDto>(x =>
            x.Status == "Canceladas" && x.Identification == "00112345678"), 2, 10), Times.Once);
    }

    [Fact]
    public async Task Listado_CedulaSinTarjetas_DevuelveListadoVacio()
    {
        _service.Setup(s => s.SearchAsync(It.IsAny<CreditCardSearchDto>(), It.IsAny<int>(), It.IsAny<int>()))
            .ReturnsAsync(OperationResultDto<PagedResultDto<CreditCardListItemDto>>.Fail(AdminCreditCardService.ClientWithoutCardsMessage));

        var page = await new GetCreditCardsQueryHandler(_service.Object, _mapper)
            .Handle(new GetCreditCardsQuery(1, 20, null, "x"), CancellationToken.None);

        Assert.Empty(page.Data);
        Assert.Equal(0, page.TotalRecords);
    }

    // ---------------- Detalle ----------------

    [Fact]
    public async Task Detalle_LosAvancesMuestranAvanceComoComercio()
    {
        _service.Setup(s => s.GetDetailAsync(1)).ReturnsAsync(OperationResultDto<CreditCardDetailDto>.Ok(new CreditCardDetailDto
        {
            Card = Card(),
            Consumptions =
            [
                new CardConsumptionRowDto { Id = 100, CreatedAt = new DateTime(2026, 7, 1), Amount = 2_500m, CommerceName = "Supermercado Demo", Status = ConsumptionStatus.Approved },
                new CardConsumptionRowDto { Id = 101, CreatedAt = new DateTime(2026, 6, 28), Amount = 1_062.50m, IsCashAdvance = true, Status = ConsumptionStatus.Rejected }
            ]
        }));

        var detail = await new GetCreditCardByIdQueryHandler(_service.Object, _mapper)
            .Handle(new GetCreditCardByIdQuery(1), CancellationToken.None);

        Assert.Equal("************1234", detail.MaskedCardNumber);
        Assert.Equal("Supermercado Demo", detail.Consumptions[0].CommerceName);
        Assert.Equal("APROBADO", detail.Consumptions[0].Status);
        Assert.Equal("AVANCE", detail.Consumptions[1].CommerceName);
        Assert.Equal("RECHAZADO", detail.Consumptions[1].Status);
    }

    [Fact]
    public async Task Detalle_TarjetaInexistente_Responde404()
    {
        _service.Setup(s => s.GetDetailAsync(9))
            .ReturnsAsync(OperationResultDto<CreditCardDetailDto>.Fail(AdminCreditCardService.CardNotFoundMessage));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            new GetCreditCardByIdQueryHandler(_service.Object, _mapper).Handle(new GetCreditCardByIdQuery(9), CancellationToken.None));
    }

    // ---------------- Asignar ----------------

    [Fact]
    public async Task Asignar_EnviaElAdministradorAutenticadoYDevuelveLaTarjeta()
    {
        _service.Setup(s => s.AssignForApiAsync("20", 50_000m, "admin-1"))
            .ReturnsAsync(OperationResultDto<CreditCardListItemDto>.Ok(Card(50_000m, 0m)));

        var card = await new AssignCreditCardCommandHandler(_service.Object, _mapper)
            .Handle(new AssignCreditCardCommand("20", 50_000m) { AdminId = "admin-1" }, CancellationToken.None);

        Assert.Equal(50_000m, card.AvailableCredit);
        Assert.Equal(0m, card.CurrentDebt);
    }

    [Fact]
    public async Task Asignar_ClienteInexistente_Responde404()
    {
        _service.Setup(s => s.AssignForApiAsync(It.IsAny<string?>(), It.IsAny<decimal?>(), It.IsAny<string>()))
            .ReturnsAsync(OperationResultDto<CreditCardListItemDto>.Fail(AdminCreditCardService.ClientNotFoundMessage));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            new AssignCreditCardCommandHandler(_service.Object, _mapper)
                .Handle(new AssignCreditCardCommand("x", 100m) { AdminId = "a" }, CancellationToken.None));
    }

    [Fact]
    public async Task Asignar_ClienteInactivo_Responde400()
    {
        _service.Setup(s => s.AssignForApiAsync(It.IsAny<string?>(), It.IsAny<decimal?>(), It.IsAny<string>()))
            .ReturnsAsync(OperationResultDto<CreditCardListItemDto>.Fail(AdminCreditCardService.ClientInactiveMessage));

        await Assert.ThrowsAsync<BusinessException>(() =>
            new AssignCreditCardCommandHandler(_service.Object, _mapper)
                .Handle(new AssignCreditCardCommand("x", 100m) { AdminId = "a" }, CancellationToken.None));
    }

    // ---------------- Límite y cancelación ----------------

    [Fact]
    public async Task EditarLimite_PorDebajoDeLaDeuda_Responde400()
    {
        _service.Setup(s => s.UpdateLimitAsync(1, 100m)).ReturnsAsync(OperationResultDto.Fail(AdminCreditCardService.LimitBelowDebtMessage));

        await Assert.ThrowsAsync<BusinessException>(() =>
            new UpdateCreditCardLimitCommandHandler(_service.Object)
                .Handle(new UpdateCreditCardLimitCommand(100m) { Id = 1 }, CancellationToken.None));
    }

    [Fact]
    public async Task EditarLimite_TarjetaInexistente_Responde404()
    {
        _service.Setup(s => s.UpdateLimitAsync(9, 100m)).ReturnsAsync(OperationResultDto.Fail(AdminCreditCardService.CardNotFoundMessage));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            new UpdateCreditCardLimitCommandHandler(_service.Object)
                .Handle(new UpdateCreditCardLimitCommand(100m) { Id = 9 }, CancellationToken.None));
    }

    [Fact]
    public async Task Cancelar_ConDeudaPendiente_Responde400ConElMensajeDelDocumento()
    {
        _service.Setup(s => s.CancelAsync(1)).ReturnsAsync(OperationResultDto.Fail(AdminCreditCardService.PendingDebtMessage));

        var ex = await Assert.ThrowsAsync<BusinessException>(() =>
            new CancelCreditCardCommandHandler(_service.Object).Handle(new CancelCreditCardCommand(1), CancellationToken.None));

        Assert.Equal("Para cancelar esta tarjeta, el cliente debe saldar la totalidad de la deuda pendiente.", ex.Message);
    }

    [Fact]
    public async Task Cancelar_Exitoso_NoLanzaExcepcion()
    {
        _service.Setup(s => s.CancelAsync(1)).ReturnsAsync(OperationResultDto.Ok());

        await new CancelCreditCardCommandHandler(_service.Object).Handle(new CancelCreditCardCommand(1), CancellationToken.None);

        _service.Verify(s => s.CancelAsync(1), Times.Once);
    }
}
