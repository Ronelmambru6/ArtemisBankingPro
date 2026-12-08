namespace ArtemisBankingPro.Core.Application.Helpers;

/// <summary>
/// Enmascara datos sensibles antes de escribirlos en logs, correos o respuestas.
/// Nunca se registran números completos de tarjeta, CVC ni sus hashes.
/// </summary>
public static class SensitiveDataMasker
{
    /// <summary>Devuelve "****1234": solo los últimos cuatro dígitos de la tarjeta.</summary>
    public static string MaskCard(string? cardNumber)
    {
        if (string.IsNullOrWhiteSpace(cardNumber))
            return "****";

        var digits = new string(cardNumber.Where(char.IsDigit).ToArray());
        return digits.Length < 4 ? "****" : "****" + digits[^4..];
    }
}
