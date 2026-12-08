namespace ArtemisBankingPro.Core.Application.ViewModels.Loans;

public class LoanIndexViewModel
{
    public IReadOnlyList<LoanListItemViewModel> Loans { get; set; } = [];

    public string? Identification { get; set; }
    public string? Status { get; set; }

    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalRecords { get; set; }

    /// <summary>Mensaje de la búsqueda por cédula (cliente inexistente o sin préstamos).</summary>
    public string? SearchMessage { get; set; }
}

public class LoanListItemViewModel
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string ClientName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int TotalInstallments { get; set; }
    public int PaidInstallments { get; set; }
    public decimal PendingAmount { get; set; }
    public decimal AnnualInterestRate { get; set; }
    public int TermInMonths { get; set; }
    public string Status { get; set; } = string.Empty;

    /// <summary>"Al día" o "En mora".</summary>
    public string ClientStatus { get; set; } = string.Empty;

    /// <summary>Solo se puede editar la tasa de préstamos activos.</summary>
    public bool CanEdit { get; set; }
}
