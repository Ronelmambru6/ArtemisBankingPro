using System.Net;
using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Dtos.Loans;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Helpers;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Core.Application.Features.Loans.Commands;

/// <summary>POST /api/loan — crea el préstamo, su tabla de amortización y el desembolso.</summary>
public record CreateLoanCommand(CreateLoanRequest Body, string AdminId) : IRequest<FeatureResult<CreatedLoanResponse>>;

public class CreateLoanCommandValidator : AbstractValidator<CreateLoanCommand>
{
    public CreateLoanCommandValidator()
    {
        RuleFor(c => c.Body.ClientId).NotEmpty().WithMessage("El cliente es requerido.");
        RuleFor(c => c.Body.CapitalAmount).NotNull().WithMessage("El monto del préstamo es requerido.")
            .GreaterThan(0).WithMessage("El monto del préstamo debe ser mayor que cero.");
        RuleFor(c => c.Body.TermInMonths).NotNull().WithMessage("El plazo es requerido.")
            .Must(t => LoanFeatureHelpers.AllowedTerms.Contains(t!.Value)).When(c => c.Body.TermInMonths.HasValue)
            .WithMessage("El plazo debe ser 6, 12, 18, 24, 30, 36, 42, 48, 54 o 60 meses.");
        RuleFor(c => c.Body.AnnualInterestRate).NotNull().WithMessage("La tasa de interés anual es requerida.")
            .GreaterThanOrEqualTo(0).WithMessage("La tasa de interés anual no puede ser negativa.");
    }
}

public class CreateLoanCommandHandler(
    ILoanManagementRepository loanRepository,
    IDashboardRepository debtRepository,
    IUserService userService,
    IEmailService emailService,
    IEnumerable<IValidator<CreateLoanCommand>> validators,
    ILogger<CreateLoanCommandHandler> logger)
    : IRequestHandler<CreateLoanCommand, FeatureResult<CreatedLoanResponse>>
{
    public async Task<FeatureResult<CreatedLoanResponse>> Handle(CreateLoanCommand request, CancellationToken cancellationToken)
    {
        var invalid = await FeatureValidation.ValidateAsync<CreateLoanCommand, CreatedLoanResponse>(validators, request, cancellationToken);
        if (invalid is not null) return invalid;

        var body = request.Body;
        var client = await userService.GetByIdAsync(body.ClientId!);
        if (client is null || client.Role != "Cliente")
            return FeatureResult<CreatedLoanResponse>.Fail(FeatureErrorType.NotFound, "El cliente indicado no existe.");
        if (!client.IsActive)
            return FeatureResult<CreatedLoanResponse>.Fail(FeatureErrorType.BadRequest, "Solo se puede asignar préstamos a clientes activos.");
        if (await loanRepository.HasActiveLoanAsync(client.Id))
            return FeatureResult<CreatedLoanResponse>.Fail(FeatureErrorType.BadRequest, "El cliente ya tiene un préstamo activo.");
        if (!await loanRepository.HasActivePrincipalAccountAsync(client.Id))
            return FeatureResult<CreatedLoanResponse>.Fail(FeatureErrorType.BadRequest,
                "El cliente no tiene una cuenta de ahorro principal activa para recibir el desembolso del préstamo.");

        var amount = body.CapitalAmount!.Value;
        var term = body.TermInMonths!.Value;
        var rate = body.AnnualInterestRate!.Value;

        // ---- Validación de alto riesgo ----
        var schedule = AmortizationCalculator.Build(amount, rate, term, DateTime.Now);
        var totalToPay = schedule.Sum(r => r.Amount);

        var activeClients = await userService.GetActiveClientIdsAsync();
        var averageDebt = activeClients.Count == 0
            ? 0m
            : Math.Round(await debtRepository.GetTotalDebtAsync(activeClients) / activeClients.Count, 2);
        var currentDebt = await debtRepository.GetTotalDebtAsync([client.Id]);
        var projectedDebt = currentDebt + totalToPay;

        if (body.ConfirmHighRisk != true && (currentDebt > averageDebt || projectedDebt > averageDebt))
        {
            var isCurrent = currentDebt > averageDebt;
            var risk = new HighRiskResponse
            {
                Message = isCurrent
                    ? "El cliente ya es un cliente de alto riesgo, ya que su deuda actual supera el umbral promedio del sistema."
                    : "Asignar este préstamo convertirá al cliente en un cliente de alto riesgo, ya que su deuda superará el umbral promedio del sistema.",
                RiskType = isCurrent ? "CurrentHighRisk" : "ProjectedHighRisk",
                CurrentDebt = currentDebt,
                ProjectedDebt = projectedDebt,
                AverageDebt = averageDebt
            };
            return FeatureResult<CreatedLoanResponse>.FailWithDetails(FeatureErrorType.Conflict, risk.Message, risk);
        }

        // ---- Creación + desembolso (atómico) ----
        var created = await loanRepository.CreateAsync(new NewLoanDto
        {
            UserId = client.Id,
            Amount = amount,
            TermInMonths = term,
            AnnualInterestRate = rate,
            AdminId = request.AdminId
        });

        logger.LogInformation("API: préstamo {LoanNumber} de {Amount} asignado al cliente {ClientId} por {AdminId}",
            created.Number, amount, client.Id, request.AdminId);

        try
        {
            await emailService.SendAsync(new EmailRequestDto
            {
                To = client.Email,
                Subject = "Préstamo aprobado",
                Body = $"""
                    <p>Hola {WebUtility.HtmlEncode(client.FullName)},</p>
                    <p>Su préstamo ha sido aprobado correctamente.</p>
                    <p>Número de préstamo: {created.Number}<br>
                    Monto aprobado: RD${amount:N2}<br>
                    Plazo: {term} meses<br>
                    Tasa de interés anual: {rate:0.##}%<br>
                    Cuota mensual: RD${created.MonthlyInstallment:N2}</p>
                    <p>El monto aprobado ha sido depositado en su cuenta de ahorro principal.</p>
                    """
            });
        }
        catch (Exception ex)
        {
            // El préstamo no se revierte si falla el correo.
            logger.LogError(ex, "No se pudo enviar el correo de aprobación del préstamo {LoanNumber}", created.Number);
        }

        return FeatureResult<CreatedLoanResponse>.Ok(new CreatedLoanResponse
        {
            Id = created.Id.ToString(),
            LoanNumber = created.Number,
            ClientId = client.Id,
            ClientFullName = client.FullName,
            CapitalAmount = amount,
            TermInMonths = term,
            AnnualInterestRate = rate,
            MonthlyInstallment = created.MonthlyInstallment,
            TotalAmountToPay = created.TotalAmountToPay,
            Status = "Activo",
            CreatedAt = created.CreatedAt
        });
    }
}
