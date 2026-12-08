using ArtemisBankingPro.Core.Domain.Common;
using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Domain.Entities;

public class CreditCard : BaseEntity
{
    /// <summary>16 dígitos, guardado como texto. En pantallas y logs solo los últimos 4.</summary>
    public string Number { get; set; } = string.Empty;

    /// <summary>Hash SHA-256 del CVC. El CVC nunca se guarda en texto plano.</summary>
    public string CvcHash { get; set; } = string.Empty;

    /// <summary>Id del cliente en Identity.</summary>
    public string UserId { get; set; } = string.Empty;

    public decimal CreditLimit { get; set; }

    /// <summary>Monto adeudado. Inicia en 0.</summary>
    public decimal Debt { get; set; }

    /// <summary>Fecha de creación + 3 años. Se muestra como MM/AA.</summary>
    public DateTime ExpirationDate { get; set; }

    public CreditCardStatus Status { get; set; } = CreditCardStatus.Active;

    /// <summary>Administrador que asignó la tarjeta.</summary>
    public string AssignedByUserId { get; set; } = string.Empty;

    public ICollection<CardConsumption> Consumptions { get; set; } = [];

    public decimal AvailableCredit => CreditLimit - Debt;
    public string LastFourDigits => Number.Length >= 4 ? Number[^4..] : Number;
}
