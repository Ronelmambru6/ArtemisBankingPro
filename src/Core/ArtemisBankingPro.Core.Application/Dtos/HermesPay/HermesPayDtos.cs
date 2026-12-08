using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Dtos.HermesPay;

public class HermesCommerceDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string? UserId { get; set; }
}

public class HermesCardDto
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string CvcHash { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public decimal CreditLimit { get; set; }
    public decimal Debt { get; set; }
    public DateTime ExpirationDate { get; set; }
    public CreditCardStatus Status { get; set; }
    public string LastFourDigits => Number.Length >= 4 ? Number[^4..] : Number;
}

public class HermesAccountDto
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
}

public class HermesTransactionDto
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public decimal Amount { get; set; }
    public string Origin { get; set; } = string.Empty;
    public TransactionStatus Status { get; set; }
}

public enum HermesPaymentOutcome
{
    Approved,
    InsufficientCredit,
    NotAvailable
}

/// <summary>Elemento del listado GET /pay/get-transactions.</summary>
public class HermesTransactionResponse
{
    public string Id { get; set; } = string.Empty;
    public DateTime TransactionDate { get; set; }
    public decimal Amount { get; set; }
    public string CardLastFourDigits { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public class HermesTransactionsPageResponse
{
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalRecords { get; init; }
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalRecords / (double)PageSize);
    public int CommerceId { get; init; }
    public string CommerceName { get; init; } = string.Empty;
    public IReadOnlyList<HermesTransactionResponse> Data { get; init; } = [];
}
