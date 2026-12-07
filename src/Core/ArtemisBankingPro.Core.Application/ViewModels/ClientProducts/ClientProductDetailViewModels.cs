namespace ArtemisBankingPro.Core.Application.ViewModels.ClientProducts;

public class ClientLoanDetailViewModel
{
    public ClientLoanViewModel Loan { get; set; } = new();
    public IReadOnlyList<LoanInstallmentViewModel> Installments { get; set; } = [];
}

public class LoanInstallmentViewModel
{
    public int Number { get; set; }
    public DateTime DueDate { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsLate { get; set; }
}

public class ClientCreditCardDetailViewModel
{
    public ClientCreditCardViewModel Card { get; set; } = new();
    public IReadOnlyList<CardConsumptionViewModel> Consumptions { get; set; } = [];
}

public class CardConsumptionViewModel
{
    public DateTime CreatedAt { get; set; }
    public decimal Amount { get; set; }
    public string Commerce { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}
