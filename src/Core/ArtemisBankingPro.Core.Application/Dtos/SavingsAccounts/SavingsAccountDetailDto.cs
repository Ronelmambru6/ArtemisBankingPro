namespace ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;

public class SavingsAccountDetailDto
{
    public SavingsAccountDto Account { get; set; } = new();
    public IReadOnlyList<AccountTransactionDto> Transactions { get; set; } = [];
}
