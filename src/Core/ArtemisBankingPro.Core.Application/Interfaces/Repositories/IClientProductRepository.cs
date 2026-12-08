using ArtemisBankingPro.Core.Application.Dtos.ClientProducts;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

/// <summary>Consultas de productos filtradas SIEMPRE por el dueño (userId).</summary>
public interface IClientProductRepository
{
    Task<IReadOnlyList<SavingsAccountDto>> GetActiveAccountsAsync(string userId);
    Task<IReadOnlyList<ClientLoanDto>> GetActiveLoansAsync(string userId, DateTime today);
    Task<IReadOnlyList<ClientCreditCardDto>> GetActiveCreditCardsAsync(string userId);

    Task<SavingsAccountDetailDto?> GetAccountDetailAsync(string userId, int accountId);
    Task<ClientLoanDetailDto?> GetLoanDetailAsync(string userId, int loanId, DateTime today);
    Task<ClientCreditCardDetailDto?> GetCreditCardDetailAsync(string userId, int cardId);
}
