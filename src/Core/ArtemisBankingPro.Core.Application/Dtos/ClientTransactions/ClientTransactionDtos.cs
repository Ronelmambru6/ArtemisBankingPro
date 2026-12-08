namespace ArtemisBankingPro.Core.Application.Dtos.ClientTransactions;

public class OptionDto
{
    public int Id { get; set; }
    public string Label { get; set; } = string.Empty;
}

/// <summary>Opciones de los selects: solo productos activos del cliente autenticado.</summary>
public class ClientTransactionOptionsDto
{
    public IReadOnlyList<OptionDto> Accounts { get; set; } = [];
    public IReadOnlyList<OptionDto> CreditCards { get; set; } = [];
    public IReadOnlyList<OptionDto> Loans { get; set; } = [];
    public IReadOnlyList<OptionDto> Beneficiaries { get; set; } = [];
}

public class ExpressTransferRequestDto
{
    public int SourceAccountId { get; set; }
    public string DestinationAccountNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

public class BeneficiaryTransferRequestDto
{
    public int SourceAccountId { get; set; }
    public int BeneficiaryId { get; set; }
    public decimal Amount { get; set; }
}

public class ClientCardPaymentRequestDto
{
    public int SourceAccountId { get; set; }
    public int CreditCardId { get; set; }
    public decimal Amount { get; set; }
}

public class ClientLoanPaymentRequestDto
{
    public int SourceAccountId { get; set; }
    public int LoanId { get; set; }
    public decimal Amount { get; set; }
}

public class TransferPreviewDto
{
    public string DestinationHolder { get; set; } = string.Empty;
    public string DestinationAccountNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

public class BeneficiaryAccountDto
{
    public int BeneficiaryId { get; set; }
    public int AccountId { get; set; }
    public string AccountNumber { get; set; } = string.Empty;
    public string AccountUserId { get; set; } = string.Empty;
    public bool AccountIsActive { get; set; }
}
