using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Payments;

namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

/// <summary>
/// Pagos a tarjetas y préstamos desde una cuenta de ahorro. Lo usa el cajero (#17)
/// y puede reutilizarlo el cliente (#21): responsibleUserId es quien ejecuta la operación.
/// </summary>
public interface IPaymentService
{
    Task<OperationResultDto<PaymentPreviewDto>> PrepareCardPaymentAsync(CardPaymentRequestDto request, string responsibleUserId);
    Task<OperationResultDto> ExecuteCardPaymentAsync(CardPaymentRequestDto request, string responsibleUserId);

    Task<OperationResultDto<PaymentPreviewDto>> PrepareLoanPaymentAsync(LoanPaymentRequestDto request, string responsibleUserId);
    Task<OperationResultDto> ExecuteLoanPaymentAsync(LoanPaymentRequestDto request, string responsibleUserId);
}
