using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Dtos.CreditCard;

/// <summary>Tarjeta para el listado y el detalle del administrador. Nunca lleva el número completo ni el CVC.</summary>
public class CreditCardListItemDto
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;

    /// <summary>Nombre y apellido del cliente (se obtiene de Identity).</summary>
    public string ClientName { get; set; } = string.Empty;

    public string LastFourDigits { get; set; } = string.Empty;
    public decimal CreditLimit { get; set; }
    public decimal Debt { get; set; }
    public DateTime ExpirationDate { get; set; }
    public CreditCardStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
}
