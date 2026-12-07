namespace ArtemisBankingPro.Core.Application.ViewModels.SavingsAccounts;

public class SavingsAccountListItemViewModel
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string ClientName { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;

    /// <summary>Solo las cuentas secundarias activas se pueden cancelar.</summary>
    public bool CanCancel { get; set; }
}
