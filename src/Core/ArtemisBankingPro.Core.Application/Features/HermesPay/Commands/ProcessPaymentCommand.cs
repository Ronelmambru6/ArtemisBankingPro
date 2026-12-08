using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Dtos.HermesPay;
using ArtemisBankingPro.Core.Application.Exceptions;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Core.Application.Features.HermesPay.Commands;

/// <summary>POST /pay/process-payment/{commerceId}</summary>
public record ProcessPaymentCommand(
    string? CardNumber,
    string? MonthExpirationCard,
    string? YearExpirationCard,
    string? Cvc,
    decimal? TransactionAmount) : IRequest<Unit>
{
    /// <summary>Datos del JWT y de la URL (los asigna el controlador; no vienen en el body).</summary>
    [JsonIgnore] public int CommerceId { get; init; }
    [JsonIgnore] public string UserId { get; init; } = string.Empty;
    [JsonIgnore] public bool IsAdministrator { get; init; }
}

public class ProcessPaymentCommandValidator : AbstractValidator<ProcessPaymentCommand>
{
    public ProcessPaymentCommandValidator()
    {
        RuleFor(x => x.CardNumber)
            .NotEmpty().WithMessage("El número de tarjeta es requerido.")
            .Must(n => string.IsNullOrWhiteSpace(n) || (n.Length == 16 && n.All(char.IsAsciiDigit)))
            .WithMessage("El número de tarjeta debe contener exactamente 16 dígitos.");

        RuleFor(x => x.MonthExpirationCard)
            .NotEmpty().WithMessage("El mes de expiración es requerido.")
            .Must(m => string.IsNullOrWhiteSpace(m) || (m.Length == 2 && m.All(char.IsAsciiDigit) && int.Parse(m) is >= 1 and <= 12))
            .WithMessage("El mes de expiración debe tener un valor válido entre 01 y 12.");

        RuleFor(x => x.YearExpirationCard)
            .NotEmpty().WithMessage("El año de expiración es requerido.")
            .Must(y => string.IsNullOrWhiteSpace(y) || (y.Length is 2 or 4 && y.All(char.IsAsciiDigit)))
            .WithMessage("El año de expiración no es válido.");

        RuleFor(x => x.Cvc)
            .NotEmpty().WithMessage("El CVC es requerido.")
            .Must(c => string.IsNullOrWhiteSpace(c) || (c.Length == 3 && c.All(char.IsAsciiDigit)))
            .WithMessage("El CVC debe contener exactamente 3 dígitos.");

        RuleFor(x => x.TransactionAmount)
            .NotNull().WithMessage("El monto de la transacción es requerido.")
            .GreaterThan(0).WithMessage("El monto de la transacción debe ser mayor que cero.");
    }
}

public class ProcessPaymentCommandHandler(
    IHermesPayRepository repository,
    IUserService userService,
    IEmailService emailService,
    ILogger<ProcessPaymentCommandHandler> logger) : IRequestHandler<ProcessPaymentCommand, Unit>
{
    public const string InvalidCardMessage = "Los datos de la tarjeta no son válidos.";
    public const string CardInactiveMessage = "La tarjeta no está activa.";
    public const string CardExpiredMessage = "La tarjeta se encuentra vencida.";
    public const string CommerceWithoutUserMessage = "El comercio no tiene un usuario asociado.";
    public const string CommerceWithoutAccountMessage = "El usuario del comercio no tiene una cuenta de ahorro principal activa.";
    public const string InsufficientCreditMessage = "El monto de la transacción excede el crédito disponible de la tarjeta.";

    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    public async Task<Unit> Handle(ProcessPaymentCommand request, CancellationToken cancellationToken)
    {
        var commerce = await HermesPayCommerceResolver.ResolveAsync(
            repository, request.IsAdministrator, request.UserId, request.CommerceId);

        if (commerce.UserId is null)
            throw new BusinessException(CommerceWithoutUserMessage);

        var account = await repository.GetActivePrincipalAccountAsync(commerce.UserId)
                      ?? throw new BusinessException(CommerceWithoutAccountMessage);

        var card = await repository.GetCardByNumberAsync(request.CardNumber!)
                   ?? throw new BusinessException(InvalidCardMessage);

        // Mes, año y CVC deben coincidir; el CVC solo se compara contra su hash SHA-256.
        if (!ExpirationMatches(card.ExpirationDate, request.MonthExpirationCard!, request.YearExpirationCard!)
            || !CvcMatches(request.Cvc!, card.CvcHash))
            throw new BusinessException(InvalidCardMessage);

        if (card.Status != CreditCardStatus.Active)
            throw new BusinessException(CardInactiveMessage);

        var now = DateTime.Now;
        if (card.ExpirationDate < now)
            throw new BusinessException(CardExpiredMessage);

        var amount = request.TransactionAmount!.Value;
        var outcome = await repository.ProcessPaymentAsync(card.Id, commerce.Id, account.Id, amount, request.UserId, now);

        if (outcome == HermesPaymentOutcome.NotAvailable)
            throw new BusinessException(InvalidCardMessage);

        if (outcome == HermesPaymentOutcome.InsufficientCredit)
        {
            logger.LogWarning(
                "Pago Hermes Pay de {Amount} rechazado por crédito insuficiente en la tarjeta terminada en {LastFour} para el comercio {CommerceId}",
                amount, card.LastFourDigits, commerce.Id);
            throw new BusinessException(InsufficientCreditMessage);
        }

        logger.LogInformation(
            "Pago Hermes Pay aprobado: {Amount} con la tarjeta terminada en {LastFour} a favor del comercio {CommerceId}",
            amount, card.LastFourDigits, commerce.Id);

        // Un fallo de correo nunca revierte el pago aprobado.
        await NotifyCardOwnerAsync(card, commerce, amount, now, cancellationToken);
        await NotifyCommerceAsync(card, commerce, amount, now, cancellationToken);

        return Unit.Value;
    }

    private static bool ExpirationMatches(DateTime expiration, string month, string year)
    {
        var fullYear = year.Length == 2 ? 2000 + int.Parse(year) : int.Parse(year);
        return expiration.Month == int.Parse(month) && expiration.Year == fullYear;
    }

    private static bool CvcMatches(string cvc, string storedHash) =>
        string.Equals(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(cvc))), storedHash, StringComparison.OrdinalIgnoreCase);

    private async Task NotifyCardOwnerAsync(
        HermesCardDto card, HermesCommerceDto commerce, decimal amount, DateTime when, CancellationToken ct)
    {
        try
        {
            var owner = await userService.GetByIdAsync(card.UserId);
            if (owner is null) return;

            var name = WebUtility.HtmlEncode(owner.FullName);
            await emailService.SendAsync(new EmailRequestDto
            {
                To = owner.Email,
                Subject = $"Consumo realizado con la tarjeta {card.LastFourDigits}",
                Body = $"""
                    <p>Hola {name},</p>
                    <p>Se ha realizado un consumo con su tarjeta terminada en {card.LastFourDigits}.</p>
                    <p>
                        Comercio: {WebUtility.HtmlEncode(commerce.Name)}<br />
                        Monto: RD${amount.ToString("N2", Culture)}<br />
                        Fecha: {when.ToString("dd/MM/yyyy", Culture)}<br />
                        Hora: {when.ToString("hh:mm:ss tt", Culture)}
                    </p>
                    <p>Si usted no reconoce esta operación, comuníquese con la entidad bancaria.</p>
                    """
            }, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar el correo de consumo al titular de la tarjeta terminada en {LastFour}", card.LastFourDigits);
        }
    }

    private async Task NotifyCommerceAsync(
        HermesCardDto card, HermesCommerceDto commerce, decimal amount, DateTime when, CancellationToken ct)
    {
        try
        {
            await emailService.SendAsync(new EmailRequestDto
            {
                To = commerce.Email,
                Subject = $"Pago recibido a través de tarjeta {card.LastFourDigits}",
                Body = $"""
                    <p>Hola {WebUtility.HtmlEncode(commerce.Name)},</p>
                    <p>Ha recibido un nuevo pago mediante Hermes Pay.</p>
                    <p>
                        Tarjeta terminada en: {card.LastFourDigits}<br />
                        Monto recibido: RD${amount.ToString("N2", Culture)}<br />
                        Fecha: {when.ToString("dd/MM/yyyy", Culture)}<br />
                        Hora: {when.ToString("hh:mm:ss tt", Culture)}
                    </p>
                    <p>Este mensaje sirve como constancia del pago recibido.</p>
                    """
            }, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar el correo de pago recibido al comercio {CommerceId}", commerce.Id);
        }
    }
}
