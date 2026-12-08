using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Dtos.Transaction;

public class TransactionDto
{
    public int Id { get; set; }
    public int SavingsAccountId { get; set; }
    public decimal Amount { get; set; }
    public TransactionType Type { get; set; }
    public TransactionStatus Status { get; set; }
    public TransactionOperation Operation { get; set; }
    public string Origin { get; set; } = string.Empty;
    public string Beneficiary { get; set; } = string.Empty;
    public string? ResponsibleUserId { get; set; }
    public DateTime CreatedAt { get; set; }
}
