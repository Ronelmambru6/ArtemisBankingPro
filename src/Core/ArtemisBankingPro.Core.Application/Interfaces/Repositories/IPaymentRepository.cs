using ArtemisBankingPro.Core.Application.Dtos.Payments;
using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

public interface IPaymentRepository
{
    Task<PaymentAccountDto?> GetActiveAccountAsync(string number);
    Task<PaymentCardDto?> GetActiveCardAsync(string number);
    Task<PaymentLoanDto?> GetActiveLoanAsync(string number);

    /// <summary>Debita la cuenta, reduce la deuda y registra el DÉBITO. False si ya no se puede aplicar.</summary>
    Task<bool> ApplyCardPaymentAsync(int accountId, int cardId, decimal amount, string responsibleUserId);

    /// <summary>Debita la cuenta, reparte el monto entre las cuotas pendientes (más antigua primero) y registra el DÉBITO.</summary>
    Task<bool> ApplyLoanPaymentAsync(int accountId, int loanId, decimal amount, string responsibleUserId);

    /// <summary>Registra el intento RECHAZADO en la cuenta origen sin tocar balances ni deudas.</summary>
    Task RegisterRejectedAsync(int accountId, decimal amount, string beneficiary, TransactionOperation operation,
        string responsibleUserId, int? creditCardId = null, int? loanId = null);
}
