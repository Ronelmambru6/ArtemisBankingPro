using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Domain.Enums;

namespace ArtemisBankingPro.UnitTests.TestUtils;

public static class TestData
{
    public const string AdminId = "admin-1";

    public static UserDto User(string id = "user-1", string role = "Cliente", bool isActive = true) => new()
    {
        Id = id,
        UserName = $"user_{id}",
        FirstName = "María",
        LastName = "Gómez",
        Identification = "00100000099",
        Email = $"{id}@test.com",
        Role = role,
        IsActive = isActive
    };

    public static SavingsAccountDto Account(
        int id = 1,
        AccountType type = AccountType.Secondary,
        SavingsAccountStatus status = SavingsAccountStatus.Active,
        decimal balance = 0m,
        string userId = "user-1") => new()
    {
        Id = id,
        Number = (100000000 + id).ToString(),
        UserId = userId,
        Balance = balance,
        Type = type,
        Status = status,
        CreatedAt = DateTime.Now
    };
}
