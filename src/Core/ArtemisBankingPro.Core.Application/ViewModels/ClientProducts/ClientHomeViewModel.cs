namespace ArtemisBankingPro.Core.Application.ViewModels.ClientProducts;

public class ClientHomeViewModel
{
    public IReadOnlyList<ClientAccountViewModel> Accounts { get; set; } = [];
    public IReadOnlyList<ClientLoanViewModel> Loans { get; set; } = [];
    public IReadOnlyList<ClientCreditCardViewModel> CreditCards { get; set; } = [];

    public bool HasProducts => Accounts.Count > 0 || Loans.Count > 0 || CreditCards.Count > 0;
}

public class ClientAccountViewModel
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public string Type { get; set; } = string.Empty;
}

public class ClientLoanViewModel
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int TotalInstallments { get; set; }
    public int PaidInstallments { get; set; }
    public decimal PendingAmount { get; set; }
    public decimal AnnualInterestRate { get; set; }
    public int TermInMonths { get; set; }
    public bool IsLate { get; set; }
    public string Status => IsLate ? "En mora" : "Al día";
}

public class ClientCreditCardViewModel
{
    public int Id { get; set; }
    public string MaskedNumber { get; set; } = string.Empty;
    public decimal CreditLimit { get; set; }
    public string Expiration { get; set; } = string.Empty;
    public decimal Debt { get; set; }
}
