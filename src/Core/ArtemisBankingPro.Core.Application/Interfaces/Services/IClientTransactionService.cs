using ArtemisBankingPro.Core.Application.Dtos.ClientTransactions;
using ArtemisBankingPro.Core.Application.Dtos.Common;

namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

public interface IClientTransactionService
{
    Task<ClientTransactionOptionsDto> GetOptionsAsync(string userId);

    Task<OperationResultDto<TransferPreviewDto>> PrepareExpressAsync(string userId, ExpressTransferRequestDto request);
    Task<OperationResultDto> ExecuteExpressAsync(string userId, ExpressTransferRequestDto request);

    Task<OperationResultDto<TransferPreviewDto>> PrepareBeneficiaryTransferAsync(string userId, BeneficiaryTransferRequestDto request);
    Task<OperationResultDto> ExecuteBeneficiaryTransferAsync(string userId, BeneficiaryTransferRequestDto request);

    Task<OperationResultDto> PayCreditCardAsync(string userId, ClientCardPaymentRequestDto request);
    Task<OperationResultDto> PayLoanAsync(string userId, ClientLoanPaymentRequestDto request);
}
