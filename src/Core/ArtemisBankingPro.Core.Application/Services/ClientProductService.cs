using ArtemisBankingPro.Core.Application.Dtos.ClientProducts;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Services;

public class ClientProductService(IClientProductRepository repository) : IClientProductService
{
    public const string ProductNotFoundMessage = "El producto seleccionado no existe.";

    public async Task<ClientProductsDto> GetActiveProductsAsync(string userId)
    {
        var accounts = await repository.GetActiveAccountsAsync(userId);

        // La principal siempre primero; las secundarias de mayor a menor balance.
        var ordered = accounts
            .OrderBy(a => a.Type == AccountType.Principal ? 0 : 1)
            .ThenByDescending(a => a.Balance)
            .ToList();

        return new ClientProductsDto
        {
            Accounts = ordered,
            Loans = await repository.GetActiveLoansAsync(userId, DateTime.Today),
            CreditCards = await repository.GetActiveCreditCardsAsync(userId)
        };
    }

    public async Task<OperationResultDto<SavingsAccountDetailDto>> GetAccountDetailAsync(string userId, int accountId)
    {
        var detail = await repository.GetAccountDetailAsync(userId, accountId);
        return detail is null
            ? OperationResultDto<SavingsAccountDetailDto>.Fail(ProductNotFoundMessage)
            : OperationResultDto<SavingsAccountDetailDto>.Ok(detail);
    }

    public async Task<OperationResultDto<ClientLoanDetailDto>> GetLoanDetailAsync(string userId, int loanId)
    {
        var detail = await repository.GetLoanDetailAsync(userId, loanId, DateTime.Today);
        return detail is null
            ? OperationResultDto<ClientLoanDetailDto>.Fail(ProductNotFoundMessage)
            : OperationResultDto<ClientLoanDetailDto>.Ok(detail);
    }

    public async Task<OperationResultDto<ClientCreditCardDetailDto>> GetCreditCardDetailAsync(string userId, int cardId)
    {
        var detail = await repository.GetCreditCardDetailAsync(userId, cardId);
        return detail is null
            ? OperationResultDto<ClientCreditCardDetailDto>.Fail(ProductNotFoundMessage)
            : OperationResultDto<ClientCreditCardDetailDto>.Ok(detail);
    }
}
