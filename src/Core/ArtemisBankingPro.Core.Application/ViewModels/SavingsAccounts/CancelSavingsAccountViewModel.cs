namespace ArtemisBankingPro.Core.Application.ViewModels.SavingsAccounts;

public class CancelSavingsAccountViewModel
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string ClientName { get; set; } = string.Empty;
    public decimal Balance { get; set; }

    public string ConfirmationMessage => $"¿Está seguro que desea cancelar la cuenta {Number}?";
}
