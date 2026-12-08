using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Dtos.CreditCard;

public class CardConsumptionDto
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public int? CommerceId { get; set; }
    public string? CommerceName { get; set; }
    public bool IsCashAdvance { get; set; }
    public ConsumptionStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
}
