using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.IntegrationTests.Support;

/// <summary>Fábricas de entidades válidas para sembrar la base de pruebas.</summary>
public static class TestEntities
{
    public const string UserId = "user-1";
    public const string AdminId = "admin-1";

    public static SavingsAccount NewAccount(
        string number = "100000001",
        string userId = UserId,
        decimal balance = 1000m,
        AccountType type = AccountType.Principal,
        SavingsAccountStatus status = SavingsAccountStatus.Active,
        DateTime? createdAt = null) => new()
    {
        Number = number,
        UserId = userId,
        Balance = balance,
        Type = type,
        Status = status,
        AssignedByUserId = AdminId,
        CreatedAt = createdAt ?? DateTime.Now
    };

    public static CreditCard NewCard(
        string number = "4111111111111111",
        string userId = UserId,
        decimal limit = 5000m,
        decimal debt = 0m,
        CreditCardStatus status = CreditCardStatus.Active,
        DateTime? expiration = null,
        DateTime? createdAt = null) => new()
    {
        Number = number,
        CvcHash = new string('A', 64),
        UserId = userId,
        CreditLimit = limit,
        Debt = debt,
        ExpirationDate = expiration ?? DateTime.Today.AddYears(3),
        Status = status,
        AssignedByUserId = AdminId,
        CreatedAt = createdAt ?? DateTime.Now
    };

    public static Commerce NewCommerce(
        string name = "Tienda Demo",
        string rnc = "101010101",
        string email = "tienda@demo.com",
        string? userId = null,
        bool isActive = true) => new()
    {
        Name = name,
        Rnc = rnc,
        Email = email,
        UserId = userId,
        IsActive = isActive,
        CreatedByUserId = AdminId
    };

    /// <summary>Préstamo activo con cuotas mensuales consecutivas, todas pendientes.</summary>
    public static Loan NewLoan(
        string number = "900000001",
        string userId = UserId,
        int installments = 6,
        decimal installmentAmount = 100m)
    {
        var loan = new Loan
        {
            Number = number,
            UserId = userId,
            Amount = installments * installmentAmount,
            TermInMonths = 6,
            AnnualInterestRate = 12m,
            Status = LoanStatus.Active,
            AssignedByUserId = AdminId
        };

        for (var i = 1; i <= installments; i++)
        {
            loan.Installments.Add(new LoanInstallment
            {
                Number = i,
                DueDate = DateTime.Today.AddMonths(i),
                Amount = installmentAmount,
                InterestAmount = 0m,
                PrincipalAmount = installmentAmount,
                PendingBalance = installmentAmount,
                Status = InstallmentStatus.Pending
            });
        }

        return loan;
    }

    public static Transaction NewTransaction(
        int accountId,
        decimal amount = 100m,
        TransactionType type = TransactionType.Credit,
        TransactionStatus status = TransactionStatus.Approved,
        TransactionOperation operation = TransactionOperation.Deposit,
        string origin = "Origen",
        string beneficiary = "Destino",
        DateTime? createdAt = null) => new()
    {
        SavingsAccountId = accountId,
        Amount = amount,
        Type = type,
        Status = status,
        Operation = operation,
        Origin = origin,
        Beneficiary = beneficiary,
        ResponsibleUserId = AdminId,
        CreatedAt = createdAt ?? DateTime.Now
    };
}
