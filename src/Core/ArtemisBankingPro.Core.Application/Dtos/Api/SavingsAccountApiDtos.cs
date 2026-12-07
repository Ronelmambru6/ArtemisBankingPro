using System.Text.Json.Serialization;
using ArtemisBankingPro.Core.Application.Dtos.Common;

namespace ArtemisBankingPro.Core.Application.Dtos.Api;

public class SavingsAccountApiDto
{
    public string Id { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientFullName { get; set; } = string.Empty;

    /// <summary>Cédula del cliente. Solo se incluye en el listado.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Identification { get; set; }

    public decimal Balance { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class AccountTransactionApiDto
{
    public string Id { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }

    /// <summary>DÉBITO o CRÉDITO.</summary>
    public string TransactionType { get; set; } = string.Empty;

    public string Origin { get; set; } = string.Empty;
    public string Beneficiary { get; set; } = string.Empty;

    /// <summary>APROBADA o RECHAZADA.</summary>
    public string Status { get; set; } = string.Empty;
}

public class SavingsAccountTransactionsApiDto
{
    public string AccountNumber { get; set; } = string.Empty;
    public string ClientFullName { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public PagedResultDto<AccountTransactionApiDto> Transactions { get; set; } = new();
}
