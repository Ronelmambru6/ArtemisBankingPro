using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;

namespace ArtemisBankingPro.Core.Application.Dtos.ClientProducts;

public class ClientProductsDto
{
    public IReadOnlyList<SavingsAccountDto> Accounts { get; set; } = [];
    public IReadOnlyList<ClientLoanDto> Loans { get; set; } = [];
    public IReadOnlyList<ClientCreditCardDto> CreditCards { get; set; } = [];
}

public class ClientLoanDetailDto
{
    public ClientLoanDto Loan { get; set; } = new();
    public IReadOnlyList<LoanInstallmentDto> Installments { get; set; } = [];
}

public class ClientCreditCardDetailDto
{
    public ClientCreditCardDto Card { get; set; } = new();
    public IReadOnlyList<CardConsumptionDto> Consumptions { get; set; } = [];
}
