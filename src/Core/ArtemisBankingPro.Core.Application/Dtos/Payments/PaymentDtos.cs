namespace ArtemisBankingPro.Core.Application.Dtos.Payments;

public class CardPaymentRequestDto
{
    public string SourceAccountNumber { get; set; } = string.Empty;
    public string CardNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

public class LoanPaymentRequestDto
{
    public string SourceAccountNumber { get; set; } = string.Empty;
    public string LoanNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

/// <summary>Datos de la pantalla de confirmación.</summary>
public class PaymentPreviewDto
{
    public string SourceAccountNumber { get; set; } = string.Empty;
    public string SourceAccountHolder { get; set; } = string.Empty;
    public string TargetHolder { get; set; } = string.Empty;

    /// <summary>Últimos 4 dígitos de la tarjeta o número del préstamo.</summary>
    public string TargetLabel { get; set; } = string.Empty;
    public decimal EnteredAmount { get; set; }
    public decimal EffectiveAmount { get; set; }
}

public class PaymentAccountDto
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public decimal Balance { get; set; }
}

public class PaymentCardDto
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public decimal Debt { get; set; }
    public string LastFourDigits => Number.Length >= 4 ? Number[^4..] : Number;
}

public class PaymentLoanDto
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public decimal PendingAmount { get; set; }
    public bool HasPendingInstallments { get; set; }
}
