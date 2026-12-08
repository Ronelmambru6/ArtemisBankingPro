namespace ArtemisBankingPro.Core.Application.Dtos.Loan;

public class LoanDetailDto
{
    public LoanListItemDto Loan { get; set; } = new();
    public IReadOnlyList<LoanInstallmentDto> Installments { get; set; } = [];
}
