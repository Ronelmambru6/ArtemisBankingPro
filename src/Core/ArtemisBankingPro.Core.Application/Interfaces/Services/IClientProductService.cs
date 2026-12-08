using ArtemisBankingPro.Core.Application.Dtos.ClientProducts;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;

namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

public interface IClientProductService
{
    Task<ClientProductsDto> GetActiveProductsAsync(string userId);
    Task<OperationResultDto<SavingsAccountDetailDto>> GetAccountDetailAsync(string userId, int accountId);
    Task<OperationResultDto<ClientLoanDetailDto>> GetLoanDetailAsync(string userId, int loanId);
    Task<OperationResultDto<ClientCreditCardDetailDto>> GetCreditCardDetailAsync(string userId, int cardId);
}
