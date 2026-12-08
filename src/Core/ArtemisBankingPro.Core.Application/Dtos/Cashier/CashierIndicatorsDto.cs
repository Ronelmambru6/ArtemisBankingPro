namespace ArtemisBankingPro.Core.Application.Dtos.Cashier;

/// <summary>Indicadores del día del cajero autenticado.</summary>
public class CashierIndicatorsDto
{
    /// <summary>Depósitos, retiros, pagos a tarjetas, pagos a préstamos y transferencias a terceros.</summary>
    public int TransactionsToday { get; set; }

    /// <summary>Solo pagos a tarjetas de crédito y pagos a préstamos.</summary>
    public int PaymentsToday { get; set; }

    public int DepositsToday { get; set; }
    public int WithdrawalsToday { get; set; }
}
