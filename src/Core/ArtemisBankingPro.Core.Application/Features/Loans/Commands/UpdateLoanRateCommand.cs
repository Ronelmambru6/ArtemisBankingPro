using System.Net;
using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Dtos.Loans;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Core.Application.Features.Loans.Commands;

/// <summary>PATCH /api/loan/{id}/rate — recalcula solo las cuotas futuras pendientes.</summary>
public record UpdateLoanRateCommand(string Id, decimal? AnnualInterestRate, string AdminId) : IRequest<FeatureResult<NoData>>;

public class UpdateLoanRateCommandValidator : AbstractValidator<UpdateLoanRateCommand>
{
    public UpdateLoanRateCommandValidator()
    {
        RuleFor(c => c.AnnualInterestRate).NotNull().WithMessage("La tasa de interés anual es requerida.")
            .GreaterThanOrEqualTo(0).WithMessage("La tasa de interés anual no puede ser negativa.");
    }
}

public class UpdateLoanRateCommandHandler(
    IApiLoanRepository repository,
    IUserService userService,
    IEmailService emailService,
    IEnumerable<IValidator<UpdateLoanRateCommand>> validators,
    ILogger<UpdateLoanRateCommandHandler> logger)
    : IRequestHandler<UpdateLoanRateCommand, FeatureResult<NoData>>
{
    public async Task<FeatureResult<NoData>> Handle(UpdateLoanRateCommand request, CancellationToken cancellationToken)
    {
        var invalid = await FeatureValidation.ValidateAsync<UpdateLoanRateCommand, NoData>(validators, request, cancellationToken);
        if (invalid is not null) return invalid;

        if (!int.TryParse(request.Id, out var id))
            return FeatureResult<NoData>.Fail(FeatureErrorType.NotFound, "El préstamo indicado no existe.");

        var rate = request.AnnualInterestRate!.Value;
        var result = await repository.UpdateRateAsync(id, rate, DateTime.Today);

        switch (result.Status)
        {
            case ApiRateChangeStatus.NotFound:
                return FeatureResult<NoData>.Fail(FeatureErrorType.NotFound, "El préstamo indicado no existe.");
            case ApiRateChangeStatus.NotActive:
                return FeatureResult<NoData>.Fail(FeatureErrorType.BadRequest, "Solo se puede modificar la tasa de interés de préstamos activos.");
            case ApiRateChangeStatus.NoFutureInstallments:
                return FeatureResult<NoData>.Fail(FeatureErrorType.BadRequest, "No existen cuotas futuras pendientes para recalcular.");
        }

        logger.LogInformation("API: tasa del préstamo {LoanNumber} cambiada a {Rate}% por {AdminId}", result.LoanNumber, rate, request.AdminId);

        try
        {
            var client = await userService.GetByIdAsync(result.UserId!);
            if (client is not null)
                await emailService.SendAsync(new EmailRequestDto
                {
                    To = client.Email,
                    Subject = "Actualización de tasa de interés de préstamo",
                    Body = $"""
                        <p>Hola {WebUtility.HtmlEncode(client.FullName)},</p>
                        <p>La tasa de interés de su préstamo {result.LoanNumber} ha sido actualizada.</p>
                        <p>Nueva tasa de interés anual: {rate:0.##}%<br>
                        Nuevo valor de la próxima cuota: RD${result.NextInstallmentAmount:N2}<br>
                        Fecha de vencimiento de la próxima cuota: {result.NextDueDate:dd/MM/yyyy}</p>
                        <p>Esta modificación aplica únicamente a las cuotas futuras pendientes.</p>
                        """
                });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar el correo de cambio de tasa del préstamo {LoanNumber}", result.LoanNumber);
        }

        return FeatureResult<NoData>.Ok(new NoData());
    }
}
