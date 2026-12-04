using ArtemisBankingPro.Core.Domain.Common;
using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Domain.Entities;

public class SavingsAccount : BaseEntity
{
    /// <summary>9 dígitos, guardado como texto. No puede repetirse ni como cuenta ni como préstamo.</summary>
    public string Number { get; set; } = string.Empty;

    /// <summary>Id del usuario dueño (cliente o comercio) en Identity.</summary>
    public string UserId { get; set; } = string.Empty;

    public decimal Balance { get; set; }
    public AccountType Type { get; set; }
    public SavingsAccountStatus Status { get; set; } = SavingsAccountStatus.Active;

    /// <summary>Administrador que asignó la cuenta.</summary>
    public string? AssignedByUserId { get; set; }

    public ICollection<Transaction> Transactions { get; set; } = [];
}
