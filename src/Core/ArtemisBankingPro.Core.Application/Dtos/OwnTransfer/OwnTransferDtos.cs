using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Dtos.OwnTransfer;

public class OwnTransferAccountDto
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public SavingsAccountStatus Status { get; set; }
}

/// <summary>Datos de la pantalla de confirmación de la transferencia entre cuentas propias.</summary>
public class OwnTransferPreviewDto
{
    public int OriginAccountId { get; set; }
    public string OriginAccountNumber { get; set; } = string.Empty;
    public int DestinationAccountId { get; set; }
    public string DestinationAccountNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

public enum OwnTransferOutcome
{
    Approved,
    AccountNotAvailable,
    InsufficientFunds
}
