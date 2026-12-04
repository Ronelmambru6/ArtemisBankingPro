using ArtemisBankingPro.Core.Domain.Common;
using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Domain.Entities;

public class CardConsumption : BaseEntity
{
    public int CreditCardId { get; set; }
    public CreditCard CreditCard { get; set; } = null!;

    /// <summary>Monto consumido o intentado (en avances incluye el 6.25% de interés).</summary>
    public decimal Amount { get; set; }

    /// <summary>Comercio del consumo. Null cuando es un avance de efectivo.</summary>
    public int? CommerceId { get; set; }
    public Commerce? Commerce { get; set; }

    /// <summary>True si es avance de efectivo (se muestra "AVANCE").</summary>
    public bool IsCashAdvance { get; set; }

    public ConsumptionStatus Status { get; set; }
}
