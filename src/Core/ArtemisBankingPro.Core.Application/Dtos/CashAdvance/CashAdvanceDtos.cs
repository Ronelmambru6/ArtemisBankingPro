using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Dtos.CashAdvance;

/// <summary>Tarjeta de crédito del cliente (solo últimos 4 dígitos para mostrar).</summary>
public class CashAdvanceCardDto
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public decimal CreditLimit { get; set; }
    public decimal Debt { get; set; }
    public DateTime ExpirationDate { get; set; }
    public CreditCardStatus Status { get; set; }

    public decimal AvailableCredit => CreditLimit - Debt;
    public string LastFour => Number.Length >= 4 ? Number[^4..] : Number;
}

public class CashAdvanceAccountDto
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public SavingsAccountStatus Status { get; set; }
}

/// <summary>Opciones de los selectores del formulario.</summary>
public class CashAdvanceFormDto
{
    public IReadOnlyList<CashAdvanceCardDto> Cards { get; set; } = [];
    public IReadOnlyList<CashAdvanceAccountDto> Accounts { get; set; } = [];
}

public enum CashAdvanceOutcome
{
    Approved,
    InsufficientCredit,
    NotAvailable
}
