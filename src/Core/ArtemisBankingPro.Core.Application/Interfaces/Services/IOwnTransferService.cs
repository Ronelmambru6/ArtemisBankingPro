using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.OwnTransfer;

namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

public interface IOwnTransferService
{
    /// <summary>Cuentas de ahorro activas del cliente para los selectores.</summary>
    Task<IReadOnlyList<OwnTransferAccountDto>> GetAccountsAsync(string clientId);

    /// <summary>Valida el formulario (registrando como RECHAZADO el intento sin fondos) y devuelve los datos de confirmación.</summary>
    Task<OperationResultDto<OwnTransferPreviewDto>> PrepareAsync(string clientId, int? originId, int? destinationId, decimal? amount);

    /// <summary>Ejecuta la transferencia y notifica al cliente (si el correo falla, la transferencia se mantiene).</summary>
    Task<OperationResultDto> ExecuteAsync(string clientId, int? originId, int? destinationId, decimal? amount);
}
