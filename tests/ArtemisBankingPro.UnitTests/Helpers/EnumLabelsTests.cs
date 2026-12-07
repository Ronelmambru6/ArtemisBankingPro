using ArtemisBankingPro.Core.Application.Helpers;
using ArtemisBankingPro.Core.Domain.Enums;
using Xunit;

namespace ArtemisBankingPro.UnitTests.Helpers;

public class EnumLabelsTests
{
    [Fact]
    public void MaskCardNumber_SoloMuestraUltimosCuatroDigitos()
    {
        Assert.Equal("**** **** **** 4321", EnumLabels.MaskCardNumber("1234567890124321"));
    }

    [Fact]
    public void ExpirationLabel_UsaFormatoMesAnio()
    {
        Assert.Equal("03/29", new DateTime(2029, 3, 15).ToExpirationLabel());
    }

    [Theory]
    [InlineData(TransactionType.Debit, "DÉBITO")]
    [InlineData(TransactionType.Credit, "CRÉDITO")]
    public void TransactionType_UsaTextosDelDocumento(TransactionType type, string expected)
    {
        Assert.Equal(expected, type.ToLabel());
    }

    [Theory]
    [InlineData(TransactionStatus.Approved, "APROBADA")]
    [InlineData(TransactionStatus.Rejected, "RECHAZADA")]
    public void TransactionStatus_UsaTextosDelDocumento(TransactionStatus status, string expected)
    {
        Assert.Equal(expected, status.ToLabel());
    }

    [Theory]
    [InlineData(ConsumptionStatus.Approved, "APROBADO")]
    [InlineData(ConsumptionStatus.Rejected, "RECHAZADO")]
    public void ConsumptionStatus_UsaTextosDelDocumento(ConsumptionStatus status, string expected)
    {
        Assert.Equal(expected, status.ToLabel());
    }
}
