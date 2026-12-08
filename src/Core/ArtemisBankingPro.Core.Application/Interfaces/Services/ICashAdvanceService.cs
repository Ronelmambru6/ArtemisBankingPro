using ArtemisBankingPro.Core.Application.Dtos.CashAdvance;
using ArtemisBankingPro.Core.Application.Dtos.Common;

namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

public interface ICashAdvanceService
{
    Task<CashAdvanceFormDto> GetFormOptionsAsync(string clientId);

    /// <summary>Valida y ejecuta el avance; notifica por correo (si falla, el avance se mantiene).</summary>
    Task<OperationResultDto> RequestAsync(string clientId, int? cardId, int? accountId, decimal? amount);
}
