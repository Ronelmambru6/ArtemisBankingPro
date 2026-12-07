namespace ArtemisBankingPro.Core.Application.Dtos.Dashboard;

/// <summary>Indicadores que salen de la base de datos del dominio.</summary>
public class FinancialIndicatorsDto
{
    public int TotalTransactions { get; set; }
    public int TodayTransactions { get; set; }
    public int TotalPayments { get; set; }
    public int TodayPayments { get; set; }
    public int ActiveLoans { get; set; }
    public int ActiveCreditCards { get; set; }
    public int ActiveSavingsAccounts { get; set; }

    /// <summary>Cuentas activas de clientes (excluye las de comercios).</summary>
    public int ActiveClientSavingsAccounts { get; set; }
}
