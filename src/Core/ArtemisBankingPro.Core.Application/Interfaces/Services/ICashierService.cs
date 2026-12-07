using ArtemisBankingPro.Core.Application.Dtos.Cashier;
using ArtemisBankingPro.Core.Application.Dtos.Common;

namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

public interface ICashierService
{
    Task<CashierIndicatorsDto> GetIndicatorsAsync(string cashierId);

    /// <summary>Valida el formulario de depósito y devuelve los datos de la pantalla de confirmación.</summary>
    Task<OperationResultDto<CashierOperationPreviewDto>> PrepareDepositAsync(string? accountNumber, decimal? amount);

    /// <summary>Ejecuta el depósito y notifica al titular (si el correo falla, el depósito se mantiene).</summary>
    Task<OperationResultDto> DepositAsync(string? accountNumber, decimal? amount, string cashierId);

    /// <summary>Valida el formulario de retiro (si no hay fondos, registra el intento como RECHAZADO).</summary>
    Task<OperationResultDto<CashierOperationPreviewDto>> PrepareWithdrawalAsync(string? accountNumber, decimal? amount, string cashierId);

    /// <summary>Ejecuta el retiro y notifica al titular (si el correo falla, el retiro se mantiene).</summary>
    Task<OperationResultDto> WithdrawAsync(string? accountNumber, decimal? amount, string cashierId);
}
