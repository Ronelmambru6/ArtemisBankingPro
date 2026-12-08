using ArtemisBankingPro.Core.Domain.Common;
using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Domain.Entities;

public class LoanInstallment : BaseEntity
{
    public int LoanId { get; set; }
    public Loan Loan { get; set; } = null!;

    /// <summary>Posición de la cuota dentro del préstamo (1..n).</summary>
    public int Number { get; set; }

    public DateTime DueDate { get; set; }

    /// <summary>Valor total de la cuota (sistema francés).</summary>
    public decimal Amount { get; set; }

    public decimal InterestAmount { get; set; }
    public decimal PrincipalAmount { get; set; }

    /// <summary>Monto que falta por pagar de esta cuota.</summary>
    public decimal PendingBalance { get; set; }

    public InstallmentStatus Status { get; set; } = InstallmentStatus.Pending;
    public bool IsLate { get; set; }
}
