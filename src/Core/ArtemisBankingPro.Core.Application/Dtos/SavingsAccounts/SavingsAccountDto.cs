using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;

public class SavingsAccountDto
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public AccountType Type { get; set; }
    public SavingsAccountStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>Nombre y apellido del dueño (se obtiene de Identity).</summary>
    public string ClientName { get; set; } = string.Empty;
}
