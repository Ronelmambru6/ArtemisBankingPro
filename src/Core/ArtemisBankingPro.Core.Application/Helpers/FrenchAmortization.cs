namespace ArtemisBankingPro.Core.Application.Helpers;

public record FrenchAmortizationRow(int Number, DateTime DueDate, decimal Amount, decimal Interest, decimal Principal);

/// <summary>
/// Sistema francés (cuota fija): C = P * [r(1+r)^n] / [(1+r)^n - 1], r = (tasa anual / 100) / 12.
/// Con tasa 0%: C = P / n. Montos redondeados a 2 decimales; la última cuota absorbe el redondeo del capital.
/// </summary>
public static class FrenchAmortization
{
    public static decimal MonthlyInstallment(decimal principal, decimal annualRate, int installments)
    {
        if (installments <= 0) throw new ArgumentOutOfRangeException(nameof(installments));
        var r = annualRate / 100m / 12m;
        if (r == 0) return Math.Round(principal / installments, 2, MidpointRounding.AwayFromZero);

        var factor = 1m;
        for (var i = 0; i < installments; i++) factor *= 1 + r; // (1 + r)^n con precisión decimal

        return Math.Round(principal * (r * factor) / (factor - 1), 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>Tabla nueva: la primera cuota vence el mismo día del mes siguiente a la creación.</summary>
    public static IReadOnlyList<FrenchAmortizationRow> Build(decimal principal, decimal annualRate, int installments, DateTime createdAt)
    {
        var dueDates = Enumerable.Range(1, installments).Select(i => createdAt.Date.AddMonths(i)).ToList();
        return Build(principal, annualRate, dueDates, firstNumber: 1);
    }

    /// <summary>Recalcula sobre fechas ya definidas (cambio de tasa de cuotas futuras).</summary>
    public static IReadOnlyList<FrenchAmortizationRow> Build(decimal principal, decimal annualRate, IReadOnlyList<DateTime> dueDates, int firstNumber)
    {
        var n = dueDates.Count;
        var r = annualRate / 100m / 12m;
        var installment = MonthlyInstallment(principal, annualRate, n);
        var balance = principal;
        var rows = new List<FrenchAmortizationRow>(n);

        for (var i = 0; i < n; i++)
        {
            var interest = Math.Round(balance * r, 2, MidpointRounding.AwayFromZero);
            var capital = installment - interest;

            if (i == n - 1)
            {
                // Última cuota: se paga exactamente el capital restante, manteniendo el valor de la cuota.
                capital = balance;
                interest = installment - capital;
                if (interest < 0) { interest = 0; }
            }

            var amount = i == n - 1 ? capital + interest : installment;
            rows.Add(new FrenchAmortizationRow(firstNumber + i, dueDates[i], amount, interest, capital));
            balance -= capital;
        }

        return rows;
    }
}
