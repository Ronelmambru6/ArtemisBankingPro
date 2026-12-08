namespace ArtemisBankingPro.Core.Application.ViewModels.CreditCards;

public class CreditCardDetailViewModel
{
    public string MaskedNumber { get; set; } = string.Empty;
    public string ClientName { get; set; } = string.Empty;
    public decimal CreditLimit { get; set; }
    public decimal Debt { get; set; }
    public string Expiration { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public IReadOnlyList<CardConsumptionRowViewModel> Consumptions { get; set; } = [];
}

public class CardConsumptionRowViewModel
{
    public DateTime CreatedAt { get; set; }
    public decimal Amount { get; set; }

    /// <summary>Nombre del comercio o "AVANCE" si es un avance de efectivo.</summary>
    public string Commerce { get; set; } = string.Empty;

    /// <summary>"APROBADO" o "RECHAZADO".</summary>
    public string Status { get; set; } = string.Empty;
}
