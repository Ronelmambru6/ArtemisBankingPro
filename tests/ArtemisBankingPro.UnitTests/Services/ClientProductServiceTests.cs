using ArtemisBankingPro.Core.Application.Dtos.ClientProducts;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.UnitTests.TestUtils;
using Moq;
using Xunit;

namespace ArtemisBankingPro.UnitTests.Services;

public class ClientProductServiceTests
{
    private readonly Mock<IClientProductRepository> _repository = new();
    private readonly ClientProductService _service;

    public ClientProductServiceTests()
    {
        _service = new ClientProductService(_repository.Object);
        _repository.Setup(r => r.GetActiveLoansAsync(It.IsAny<string>(), It.IsAny<DateTime>())).ReturnsAsync(new List<ClientLoanDto>());
        _repository.Setup(r => r.GetActiveCreditCardsAsync(It.IsAny<string>())).ReturnsAsync(new List<ClientCreditCardDto>());
    }

    [Fact]
    public async Task GetActiveProducts_PrincipalPrimeroYSecundariasPorBalanceDescendente()
    {
        _repository.Setup(r => r.GetActiveAccountsAsync("user-1")).ReturnsAsync(new List<SavingsAccountDto>
        {
            TestData.Account(1, AccountType.Secondary, balance: 100m),
            TestData.Account(2, AccountType.Secondary, balance: 900m),
            TestData.Account(3, AccountType.Principal, balance: 50m),
            TestData.Account(4, AccountType.Secondary, balance: 500m)
        });

        var result = await _service.GetActiveProductsAsync("user-1");

        Assert.Equal(new[] { 3, 2, 4, 1 }, result.Accounts.Select(a => a.Id).ToArray());
    }

    [Fact]
    public async Task GetAccountDetail_CuentaAjena_DevuelveNoExiste()
    {
        _repository.Setup(r => r.GetAccountDetailAsync("user-1", 7)).ReturnsAsync((SavingsAccountDetailDto?)null);

        var result = await _service.GetAccountDetailAsync("user-1", 7);

        Assert.False(result.Success);
        Assert.Equal(ClientProductService.ProductNotFoundMessage, result.Error);
    }

    [Fact]
    public async Task GetLoanDetail_PrestamoAjeno_DevuelveNoExiste()
    {
        _repository.Setup(r => r.GetLoanDetailAsync("user-1", 3, It.IsAny<DateTime>()))
            .ReturnsAsync((ClientLoanDetailDto?)null);

        var result = await _service.GetLoanDetailAsync("user-1", 3);

        Assert.False(result.Success);
    }
}
