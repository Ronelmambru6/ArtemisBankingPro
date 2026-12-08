using ArtemisBankingPro.Core.Domain.Common;

namespace ArtemisBankingPro.Core.Domain.Entities;

/// <summary>
/// Relación cliente → cuenta beneficiaria. Nombre y apellido se obtienen del dueño de la cuenta.
/// </summary>
public class Beneficiary : BaseEntity
{
    /// <summary>Cliente que registró al beneficiario.</summary>
    public string UserId { get; set; } = string.Empty;

    public int SavingsAccountId { get; set; }
    public SavingsAccount SavingsAccount { get; set; } = null!;
}
