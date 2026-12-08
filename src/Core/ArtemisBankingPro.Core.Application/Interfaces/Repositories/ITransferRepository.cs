using ArtemisBankingPro.Core.Application.Dtos.ClientTransactions;
using ArtemisBankingPro.Core.Application.Dtos.Payments;
using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

public interface ITransferRepository
{
    /// <summary>Cuenta activa que pertenece al usuario; null si no es suya o no está activa.</summary>
    Task<PaymentAccountDto?> GetOwnedActiveAccountAsync(int accountId, string userId);

    Task<string?> GetOwnedActiveCardNumberAsync(int cardId, string userId);
    Task<string?> GetOwnedActiveLoanNumberAsync(int loanId, string userId);

    Task<IReadOnlyList<BeneficiaryAccountDto>> GetBeneficiariesAsync(string userId);
    Task<BeneficiaryAccountDto?> GetBeneficiaryAsync(int beneficiaryId, string userId);

    /// <summary>
    /// DÉBITO en la cuenta origen y CRÉDITO en la destino en una sola operación atómica.
    /// False si ya no hay fondos o alguna cuenta dejó de estar activa. Reutilizable en el #23.
    /// </summary>
    Task<bool> ApplyTransferAsync(int sourceAccountId, int destinationAccountId, decimal amount,
        TransactionOperation operation, string responsibleUserId);
}
