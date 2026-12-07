namespace ArtemisBankingPro.Core.Application.Helpers;

/// <summary>Una cuota de la tabla de amortización (aún sin guardar).</summary>
public record LoanScheduleRow(int Number, DateTime DueDate, decimal Amount, decimal InterestAmount, decimal PrincipalAmount);

/// <summary>Cálculos del préstamo con el sistema francés de amortización (cuota fija).</summary>
public static class LoanCalculator
{
    /// <summary>Plazos permitidos en meses: de 6 a 60 en intervalos de 6.</summary>
    public static readonly IReadOnlyList<int> AllowedTerms = [6, 12, 18, 24, 30, 36, 42, 48, 54, 60];

    public static bool IsValidTerm(int term) => AllowedTerms.Contains(term);

    /// <summary>Tasa mensual: (tasa anual / 100) / 12.</summary>
    public static decimal MonthlyRate(decimal annualRate) => annualRate / 100m / 12m;

    /// <summary>
    /// C = P * [r(1+r)^n] / [(1+r)^n - 1]. Con tasa 0%: C = P / n. Redondeada a 2 decimales.
    /// </summary>
    public static decimal MonthlyPayment(decimal principal, decimal annualRate, int installments)
    {
        if (installments <= 0)
            throw new ArgumentOutOfRangeException(nameof(installments), "La cantidad de cuotas debe ser mayor que cero.");

        if (annualRate == 0m)
            return Round(principal / installments);

        var r = (double)MonthlyRate(annualRate);
        var factor = Math.Pow(1 + r, installments);
        var payment = (double)principal * (r * factor) / (factor - 1);

        return Round((decimal)payment);
    }

    /// <summary>Tabla de amortización para un préstamo nuevo: una cuota por mes, a partir del mes siguiente a la creación.</summary>
    public static IReadOnlyList<LoanScheduleRow> BuildSchedule(decimal principal, decimal annualRate, int term, DateTime createdAt)
    {
        var dueDates = Enumerable.Range(1, term).Select(i => createdAt.AddMonths(i)).ToList();
        return BuildSchedule(principal, annualRate, dueDates);
    }

    /// <summary>
    /// Tabla de amortización para un saldo de capital y unas fechas de vencimiento dadas
    /// (también se usa para recalcular las cuotas futuras al cambiar la tasa).
    /// La última cuota ajusta el capital para que el saldo termine exactamente en cero.
    /// </summary>
    public static IReadOnlyList<LoanScheduleRow> BuildSchedule(decimal principal, decimal annualRate, IReadOnlyList<DateTime> dueDates)
    {
        var n = dueDates.Count;
        var payment = MonthlyPayment(principal, annualRate, n);
        var monthlyRate = MonthlyRate(annualRate);

        var rows = new List<LoanScheduleRow>(n);
        var balance = principal;

        for (var i = 1; i <= n; i++)
        {
            var interest = Round(balance * monthlyRate);
            var capital = i == n ? balance : Round(payment - interest);
            var amount = capital + interest;

            rows.Add(new LoanScheduleRow(i, dueDates[i - 1], amount, interest, capital));
            balance -= capital;
        }

        return rows;
    }

    /// <summary>Total a pagar = suma de todas las cuotas de la tabla.</summary>
    public static decimal TotalToPay(IEnumerable<LoanScheduleRow> schedule) => schedule.Sum(r => r.Amount);

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
