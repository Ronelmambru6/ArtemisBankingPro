using ArtemisBankingPro.Core.Domain.Common;
using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Domain.Entities;

public class Loan : BaseEntity
{
    /// <summary>9 dígitos, guardado como texto. No puede repetirse ni como préstamo ni como cuenta.</summary>
    public string Number { get; set; } = string.Empty;

    /// <summary>Id del cliente en Identity.</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>Capital aprobado.</summary>
    public decimal Amount { get; set; }

    /// <summary>Plazo en meses: 6 a 60, en intervalos de 6.</summary>
    public int TermInMonths { get; set; }

    public decimal AnnualInterestRate { get; set; }
    public LoanStatus Status { get; set; } = LoanStatus.Active;

    /// <summary>Administrador que asignó el préstamo.</summary>
    public string AssignedByUserId { get; set; } = string.Empty;

    public ICollection<LoanInstallment> Installments { get; set; } = [];
}
