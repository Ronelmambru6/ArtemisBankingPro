namespace ArtemisBankingPro.Core.Application.ViewModels.SavingsAccounts;

public class SavingsAccountIndexViewModel
{
    public IReadOnlyList<SavingsAccountListItemViewModel> Accounts { get; set; } = [];

    public string? Identification { get; set; }
    public string? Status { get; set; }
    public string? Type { get; set; }

    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalRecords { get; set; }

    /// <summary>Mensaje de la búsqueda por cédula (cliente inexistente o sin cuentas).</summary>
    public string? SearchMessage { get; set; }
}
