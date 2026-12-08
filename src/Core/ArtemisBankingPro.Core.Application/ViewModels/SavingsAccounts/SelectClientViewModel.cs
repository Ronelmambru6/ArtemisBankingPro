namespace ArtemisBankingPro.Core.Application.ViewModels.SavingsAccounts;

public class SelectClientViewModel
{
    public string? Identification { get; set; }
    public string? SelectedClientId { get; set; }
    public IReadOnlyList<ClientOptionViewModel> Clients { get; set; } = [];
}

public class ClientOptionViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Identification { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public decimal TotalDebt { get; set; }
}
