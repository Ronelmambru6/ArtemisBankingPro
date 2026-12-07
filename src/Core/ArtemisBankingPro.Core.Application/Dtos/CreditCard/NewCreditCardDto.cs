namespace ArtemisBankingPro.Core.Application.Dtos.CreditCard;

/// <summary>Datos validados para crear la tarjeta. El número y el CVC los genera el repositorio.</summary>
public class NewCreditCardDto
{
    public string ClientId { get; set; } = string.Empty;
    public string AdminId { get; set; } = string.Empty;
    public decimal CreditLimit { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreditCardCreatedDto
{
    public int Id { get; set; }
    public string LastFourDigits { get; set; } = string.Empty;
    public DateTime ExpirationDate { get; set; }
}
