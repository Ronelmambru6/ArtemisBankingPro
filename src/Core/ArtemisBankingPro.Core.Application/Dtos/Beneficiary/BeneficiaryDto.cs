using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Dtos.Beneficiary;

/// <summary>El nombre y apellido del beneficiario se obtienen del dueño de la cuenta (Identity).</summary>
public class BeneficiaryDto
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int SavingsAccountId { get; set; }
    public string AccountNumber { get; set; } = string.Empty;
    public string AccountOwnerId { get; set; } = string.Empty;
    public SavingsAccountStatus AccountStatus { get; set; }
    public DateTime CreatedAt { get; set; }
}
