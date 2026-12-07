using ArtemisBankingPro.Core.Application.Dtos.Cashier;
using ArtemisBankingPro.Core.Application.Dtos.Common;

namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

public interface IThirdPartyTransferService
{
    /// <summary>Valida el formulario (registrando como RECHAZADO el intento sin fondos) y devuelve los datos de confirmación.</summary>
    Task<OperationResultDto<ThirdPartyTransferPreviewDto>> PrepareAsync(
        string? originNumber, string? destinationNumber, decimal? amount, string cashierId);

    /// <summary>Ejecuta la transacción y notifica a ambos titulares (si un correo falla, la transacción se mantiene).</summary>
    Task<OperationResultDto> ExecuteAsync(
        string? originNumber, string? destinationNumber, decimal? amount, string cashierId);
}
