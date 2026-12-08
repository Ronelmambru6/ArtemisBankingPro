using ArtemisBankingPro.Core.Application.Dtos.Common;

namespace ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;

/// <summary>Cuenta con su historial de transacciones paginado (Web API).</summary>
public class SavingsAccountTransactionsDto
{
    public SavingsAccountDto Account { get; set; } = new();
    public PagedResultDto<AccountTransactionDto> Transactions { get; set; } = new();
}
