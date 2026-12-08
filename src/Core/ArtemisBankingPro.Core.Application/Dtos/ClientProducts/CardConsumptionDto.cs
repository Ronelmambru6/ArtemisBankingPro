using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Dtos.ClientProducts;

public class CardConsumptionDto
{
    public DateTime CreatedAt { get; set; }
    public decimal Amount { get; set; }
    public string? CommerceName { get; set; }
    public bool IsCashAdvance { get; set; }
    public ConsumptionStatus Status { get; set; }
}
