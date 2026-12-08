namespace ArtemisBankingPro.Core.Application.ViewModels.SavingsAccounts;

public class SavingsAccountDetailViewModel
{
    public string Number { get; set; } = string.Empty;
    public string ClientName { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public IReadOnlyList<AccountTransactionViewModel> Transactions { get; set; } = [];
}

public class AccountTransactionViewModel
{
    public DateTime CreatedAt { get; set; }
    public decimal Amount { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Beneficiary { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}
