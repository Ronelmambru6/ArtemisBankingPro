using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Dtos.Loan;

/// <summary>Préstamo para el listado y el detalle del administrador.</summary>
public class LoanListItemDto
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;

    /// <summary>Nombre y apellido del cliente (se obtiene de Identity).</summary>
    public string ClientName { get; set; } = string.Empty;

    public decimal Amount { get; set; }
    public int TermInMonths { get; set; }
    public decimal AnnualInterestRate { get; set; }
    public LoanStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }

    public int TotalInstallments { get; set; }
    public int PaidInstallments { get; set; }

    /// <summary>Suma del saldo pendiente de todas las cuotas.</summary>
    public decimal PendingAmount { get; set; }

    /// <summary>En mora: al menos una cuota vencida y no pagada completamente.</summary>
    public bool IsInArrears { get; set; }
}
