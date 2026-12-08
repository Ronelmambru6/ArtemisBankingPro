namespace ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;

public class ClientWithDebtDto
{
    public string Id { get; set; } = string.Empty;
    public string Identification { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public decimal TotalDebt { get; set; }
}
