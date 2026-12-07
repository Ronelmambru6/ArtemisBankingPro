namespace ArtemisBankingPro.Core.Application.ViewModels.CreditCards;

public class CreditCardIndexViewModel
{
    public IReadOnlyList<CreditCardListItemViewModel> Cards { get; set; } = [];

    public string? Identification { get; set; }
    public string? Status { get; set; }

    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalRecords { get; set; }

    /// <summary>Mensaje de la búsqueda por cédula (cliente inexistente o sin tarjetas).</summary>
    public string? SearchMessage { get; set; }
}

public class CreditCardListItemViewModel
{
    public int Id { get; set; }

    /// <summary>Solo los últimos 4 dígitos visibles: "**** **** **** 1234".</summary>
    public string MaskedNumber { get; set; } = string.Empty;

    public string ClientName { get; set; } = string.Empty;
    public decimal CreditLimit { get; set; }

    /// <summary>MM/AA.</summary>
    public string Expiration { get; set; } = string.Empty;

    public decimal Debt { get; set; }
    public string Status { get; set; } = string.Empty;

    /// <summary>Solo las tarjetas activas se pueden editar o cancelar.</summary>
    public bool CanModify { get; set; }
}
