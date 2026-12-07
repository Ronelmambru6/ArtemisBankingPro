using ArtemisBankingPro.Core.Application.ViewModels.SavingsAccounts;

namespace ArtemisBankingPro.Core.Application.ViewModels.Loans;

public class SelectLoanClientViewModel
{
    public string? Identification { get; set; }
    public string? SelectedClientId { get; set; }
    public decimal AverageDebt { get; set; }
    public IReadOnlyList<ClientOptionViewModel> Clients { get; set; } = [];
}
