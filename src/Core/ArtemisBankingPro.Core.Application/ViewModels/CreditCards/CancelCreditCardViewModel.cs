namespace ArtemisBankingPro.Core.Application.ViewModels.CreditCards;

public class CancelCreditCardViewModel
{
    public int Id { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string LastFourDigits { get; set; } = string.Empty;

    /// <summary>"¿Está seguro que desea cancelar la tarjeta [XXXX]?"</summary>
    public string ConfirmationMessage { get; set; } = string.Empty;
}
