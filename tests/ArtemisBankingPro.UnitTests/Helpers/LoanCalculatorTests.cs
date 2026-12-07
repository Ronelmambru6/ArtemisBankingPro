using ArtemisBankingPro.Core.Application.Helpers;

namespace ArtemisBankingPro.UnitTests.Helpers;

public class LoanCalculatorTests
{
    [Theory]
    [InlineData(6)]
    [InlineData(12)]
    [InlineData(30)]
    [InlineData(60)]
    public void PlazosPermitidos_SonValidos(int term) => Assert.True(LoanCalculator.IsValidTerm(term));

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(7)]
    [InlineData(61)]
    [InlineData(66)]
    public void PlazosNoPermitidos_SonInvalidos(int term) => Assert.False(LoanCalculator.IsValidTerm(term));

    [Fact]
    public void CuotaConTasaCero_EsCapitalEntreCuotas()
    {
        Assert.Equal(1000m, LoanCalculator.MonthlyPayment(12000m, 0m, 12));
    }

    [Fact]
    public void CuotaSistemaFrances_CoincideConLaFormula()
    {
        // C = P * [r(1+r)^n] / [(1+r)^n - 1] con P = 100,000, 12% anual (r = 1%) y n = 12.
        Assert.Equal(8884.88m, LoanCalculator.MonthlyPayment(100_000m, 12m, 12));
    }

    [Fact]
    public void TablaDeAmortizacion_TieneUnaCuotaPorMesYTerminaEnCero()
    {
        var schedule = LoanCalculator.BuildSchedule(100_000m, 12m, 12, new DateTime(2025, 7, 5));

        Assert.Equal(12, schedule.Count);
        Assert.Equal(100_000m, schedule.Sum(r => r.PrincipalAmount));
        Assert.All(schedule, r => Assert.Equal(r.Amount, r.InterestAmount + r.PrincipalAmount));
        Assert.Equal(Enumerable.Range(1, 12), schedule.Select(r => r.Number));
    }

    [Fact]
    public void PrimeraCuota_VenceElMismoDiaDelMesSiguiente()
    {
        var schedule = LoanCalculator.BuildSchedule(10_000m, 10m, 6, new DateTime(2025, 7, 5));

        Assert.Equal(new DateTime(2025, 8, 5), schedule[0].DueDate);
        Assert.Equal(new DateTime(2025, 9, 5), schedule[1].DueDate);
        Assert.Equal(new DateTime(2026, 1, 5), schedule[5].DueDate);
    }

    [Fact]
    public void FinDeMes_NoAcumulaDesfase()
    {
        var schedule = LoanCalculator.BuildSchedule(10_000m, 10m, 6, new DateTime(2027, 1, 31));

        Assert.Equal(new DateTime(2027, 2, 28), schedule[0].DueDate);
        Assert.Equal(new DateTime(2027, 3, 31), schedule[1].DueDate);
    }

    [Fact]
    public void ElInteresDeLaPrimeraCuota_EsElSaldoPorLaTasaMensual()
    {
        var schedule = LoanCalculator.BuildSchedule(100_000m, 12m, 12, DateTime.Today);

        Assert.Equal(1000m, schedule[0].InterestAmount);
        Assert.Equal(7884.88m, schedule[0].PrincipalAmount);
    }

    [Fact]
    public void TotalAPagar_EsLaSumaDeLasCuotas()
    {
        var schedule = LoanCalculator.BuildSchedule(12_000m, 0m, 12, DateTime.Today);

        Assert.Equal(12_000m, LoanCalculator.TotalToPay(schedule));
    }
}
