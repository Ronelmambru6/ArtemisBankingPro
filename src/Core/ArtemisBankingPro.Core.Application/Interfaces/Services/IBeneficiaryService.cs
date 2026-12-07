using ArtemisBankingPro.Core.Application.Dtos.Beneficiary;
using ArtemisBankingPro.Core.Application.Dtos.Common;

namespace ArtemisBankingPro.Core.Application.Interfaces.Services;

public interface IBeneficiaryService
{
    /// <summary>Beneficiarios del cliente cuya cuenta sigue activa, con nombre y apellido del propietario.</summary>
    Task<IReadOnlyList<BeneficiaryListItemDto>> GetBeneficiariesAsync(string clientId);

    /// <summary>Valida el número de cuenta y registra al beneficiario del cliente.</summary>
    Task<OperationResultDto> AddAsync(string clientId, string? accountNumber);

    /// <summary>Elimina solo la relación del cliente con el beneficiario (no la cuenta ni sus transacciones).</summary>
    Task<OperationResultDto> RemoveAsync(string clientId, int beneficiaryId);
}
