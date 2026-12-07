using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Dtos.CreditCard;

/// <summary>
/// Nunca expone el número completo ni el hash del CVC: solo los últimos 4 dígitos
/// y el número enmascarado.
/// </summary>
public class CreditCardDto
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string LastFourDigits { get; set; } = string.Empty;
    public string MaskedNumber { get; set; } = string.Empty;
    public decimal CreditLimit { get; set; }
    public decimal Debt { get; set; }
    public decimal AvailableCredit { get; set; }
    public DateTime ExpirationDate { get; set; }

    /// <summary>Fecha de expiración en formato MM/AA.</summary>
    public string ExpirationDisplay { get; set; } = string.Empty;

    public CreditCardStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }

    public List<CardConsumptionDto> Consumptions { get; set; } = [];
}
