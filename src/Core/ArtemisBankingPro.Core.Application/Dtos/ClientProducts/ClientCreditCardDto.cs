namespace ArtemisBankingPro.Core.Application.Dtos.ClientProducts;

public class ClientCreditCardDto
{
    public int Id { get; set; }

    /// <summary>Número completo: solo se usa para enmascararlo; nunca se envía a la vista.</summary>
    public string Number { get; set; } = string.Empty;
    public decimal CreditLimit { get; set; }
    public DateTime ExpirationDate { get; set; }
    public decimal Debt { get; set; }
}
