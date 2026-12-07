using System.Security.Cryptography;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Services;

public class ProductNumberGenerator(ApplicationContext context) : IProductNumberGenerator
{
    private const int MaxAttempts = 20;

    public async Task<string> GenerateAsync()
    {
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            // 9 dígitos exactos (100000000 - 999999999).
            var number = RandomNumberGenerator.GetInt32(100_000_000, 1_000_000_000).ToString();

            var usedByAccount = await context.SavingsAccounts.AnyAsync(a => a.Number == number);
            var usedByLoan = await context.Loans.AnyAsync(l => l.Number == number);

            if (!usedByAccount && !usedByLoan)
                return number;
        }

        throw new InvalidOperationException("No fue posible generar un número de producto único.");
    }
}
