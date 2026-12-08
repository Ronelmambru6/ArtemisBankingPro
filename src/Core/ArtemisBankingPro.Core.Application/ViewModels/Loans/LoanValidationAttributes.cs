using System.ComponentModel.DataAnnotations;
using ArtemisBankingPro.Core.Application.Helpers;

namespace ArtemisBankingPro.Core.Application.ViewModels.Loans;

/// <summary>El plazo debe ser 6, 12, 18... hasta 60 meses.</summary>
[AttributeUsage(AttributeTargets.Property)]
public class LoanTermAttribute : ValidationAttribute
{
    public LoanTermAttribute() => ErrorMessage = "El plazo seleccionado no es válido.";

    // El caso "vacío" lo cubre [Required].
    public override bool IsValid(object? value) => value is null || (value is int term && LoanCalculator.IsValidTerm(term));
}

/// <summary>La tasa no puede ser negativa (y no puede exceder 100%, límite de la columna decimal).</summary>
[AttributeUsage(AttributeTargets.Property)]
public class AnnualRateAttribute : ValidationAttribute
{
    public const decimal MaxRate = 100m;

    public override bool IsValid(object? value)
    {
        if (value is null)
            return true;

        var rate = (decimal)value;
        if (rate < 0)
        {
            ErrorMessage = "La tasa de interés anual no puede ser negativa.";
            return false;
        }

        if (rate > MaxRate)
        {
            ErrorMessage = $"La tasa de interés anual no puede ser mayor que {MaxRate:0}%.";
            return false;
        }

        return true;
    }
}
