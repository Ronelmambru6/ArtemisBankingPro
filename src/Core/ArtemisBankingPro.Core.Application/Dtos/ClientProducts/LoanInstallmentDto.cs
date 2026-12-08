using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Dtos.ClientProducts;

public class LoanInstallmentDto
{
    public int Number { get; set; }
    public DateTime DueDate { get; set; }
    public decimal Amount { get; set; }
    public decimal PendingBalance { get; set; }
    public InstallmentStatus Status { get; set; }

    /// <summary>Atrasada: fecha de pago vencida y no saldada completamente.</summary>
    public bool IsLate { get; set; }
}
