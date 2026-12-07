using System.Text.Json.Serialization;

namespace ArtemisBankingPro.Core.Application.Dtos.Api;

/// <summary>Tarjeta de crédito en las respuestas de la API. Nunca incluye el número completo ni el CVC.</summary>
public class CreditCardApiDto
{
    public string Id { get; set; } = string.Empty;
    public string MaskedCardNumber { get; set; } = string.Empty;
    public string LastFourDigits { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientFullName { get; set; } = string.Empty;
    public decimal CreditLimit { get; set; }
    public decimal AvailableCredit { get; set; }
    public decimal CurrentDebt { get; set; }

    /// <summary>MM/AA</summary>
    public string ExpirationDate { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class CreditCardDetailApiDto
{
    public string Id { get; set; } = string.Empty;
    public string MaskedCardNumber { get; set; } = string.Empty;
    public string LastFourDigits { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientFullName { get; set; } = string.Empty;
    public decimal CreditLimit { get; set; }
    public decimal AvailableCredit { get; set; }
    public decimal CurrentDebt { get; set; }
    public string ExpirationDate { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public IReadOnlyList<CardConsumptionApiDto> Consumptions { get; set; } = [];
}

public class CardConsumptionApiDto
{
    public string Id { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }

    /// <summary>Nombre del comercio; "AVANCE" para los avances de efectivo.</summary>
    public string CommerceName { get; set; } = string.Empty;

    /// <summary>APROBADO o RECHAZADO.</summary>
    public string Status { get; set; } = string.Empty;
}
