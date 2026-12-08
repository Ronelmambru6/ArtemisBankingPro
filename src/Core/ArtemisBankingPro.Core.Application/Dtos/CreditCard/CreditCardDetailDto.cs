using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Dtos.CreditCard;

public class CreditCardDetailDto
{
    public CreditCardListItemDto Card { get; set; } = new();
    public IReadOnlyList<CardConsumptionRowDto> Consumptions { get; set; } = [];
}

public class CardConsumptionRowDto
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public decimal Amount { get; set; }

    /// <summary>Null en los avances de efectivo (se muestra "AVANCE").</summary>
    public string? CommerceName { get; set; }

    public bool IsCashAdvance { get; set; }
    public ConsumptionStatus Status { get; set; }
}
