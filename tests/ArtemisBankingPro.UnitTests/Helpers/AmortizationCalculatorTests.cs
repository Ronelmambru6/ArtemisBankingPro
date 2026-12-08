using ArtemisBankingPro.Core.Application.Helpers;
using Xunit;

namespace ArtemisBankingPro.UnitTests.Helpers;

public class AmortizationCalculatorTests
{
    [Fact]
    public void Build_EjemploDelDocumento_CoincideConLaTabla()
    {
        // RD$100,000 al 12% anual a 12 meses (ejemplo de la API de préstamos).
        var rows = AmortizationCalculator.Build(100_000m, 12m, 12, new DateTime(2026, 7, 1));

        Assert.Equal(12, rows.Count);
        Assert.All(rows, r => Assert.Equal(8884.88m, r.Amount));
        Assert.Equal(1000.00m, rows[0].Interest);
        Assert.Equal(7884.88m, rows[0].Principal);
        Assert.Equal(921.15m, rows[1].Interest);
        Assert.Equal(7963.73m, rows[1].Principal);
        Assert.Equal(106_618.56m, rows.Sum(r => r.Amount));
        Assert.Equal(100_000m, rows.Sum(r => r.Principal));
    }

    [Fact]
    public void Build_PrimeraCuotaVenceElMismoDiaDelMesSiguiente()
    {
        var rows = AmortizationCalculator.Build(6000m, 10m, 6, new DateTime(2025, 7, 5));

        Assert.Equal(new DateTime(2025, 8, 5), rows[0].DueDate);
        Assert.Equal(new DateTime(2025, 9, 5), rows[1].DueDate);
    }

    [Fact]
    public void MonthlyInstallment_TasaCero_DivideElCapitalEntreLasCuotas()
    {
        Assert.Equal(1000m, AmortizationCalculator.MonthlyInstallment(12_000m, 0m, 12));
    }
}
