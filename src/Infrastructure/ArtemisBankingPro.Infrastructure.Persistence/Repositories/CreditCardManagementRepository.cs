using System.Security.Cryptography;
using System.Text;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.CreditCard;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class CreditCardManagementRepository(ApplicationContext context) : ICreditCardManagementRepository
{
    private const int MaxNumberAttempts = 20;

    public async Task<PagedResultDto<CreditCardListItemDto>> GetPagedAsync(
        string? userId, CreditCardStatus? status, bool activeFirst, int page, int pageSize)
    {
        var query = context.CreditCards.AsNoTracking();

        if (userId is not null) query = query.Where(c => c.UserId == userId);
        if (status is not null) query = query.Where(c => c.Status == status);

        var total = await query.CountAsync();

        var ordered = activeFirst
            ? query.OrderBy(c => c.Status == CreditCardStatus.Active ? 0 : 1).ThenByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)
            : query.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id);

        var data = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CreditCardListItemDto
            {
                Id = c.Id,
                UserId = c.UserId,
                LastFourDigits = c.Number.Substring(12, 4),
                CreditLimit = c.CreditLimit,
                Debt = c.Debt,
                ExpirationDate = c.ExpirationDate,
                Status = c.Status,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync();

        return new PagedResultDto<CreditCardListItemDto>
        {
            Page = page,
            PageSize = pageSize,
            TotalRecords = total,
            Data = data
        };
    }

    public Task<bool> UserHasCardsAsync(string userId) =>
        context.CreditCards.AnyAsync(c => c.UserId == userId);

    public Task<CreditCardListItemDto?> GetByIdAsync(int id) =>
        context.CreditCards.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CreditCardListItemDto
            {
                Id = c.Id,
                UserId = c.UserId,
                LastFourDigits = c.Number.Substring(12, 4),
                CreditLimit = c.CreditLimit,
                Debt = c.Debt,
                ExpirationDate = c.ExpirationDate,
                Status = c.Status,
                CreatedAt = c.CreatedAt
            })
            .FirstOrDefaultAsync();

    public async Task<IReadOnlyList<CardConsumptionRowDto>> GetConsumptionsAsync(int cardId) =>
        await context.CardConsumptions.AsNoTracking()
            .Where(x => x.CreditCardId == cardId)
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Select(x => new CardConsumptionRowDto
            {
                Id = x.Id,
                CreatedAt = x.CreatedAt,
                Amount = x.Amount,
                CommerceName = x.Commerce != null ? x.Commerce.Name : null,
                IsCashAdvance = x.IsCashAdvance,
                Status = x.Status
            })
            .ToListAsync();

    public async Task<CreditCardCreatedDto> CreateAsync(NewCreditCardDto data)
    {
        var card = new CreditCard
        {
            Number = await GenerateUniqueNumberAsync(),
            CvcHash = HashCvc(GenerateCvc()), // El CVC en texto plano no se guarda ni se devuelve.
            UserId = data.ClientId,
            CreditLimit = data.CreditLimit,
            Debt = 0m,
            ExpirationDate = data.CreatedAt.AddYears(3),
            Status = CreditCardStatus.Active,
            AssignedByUserId = data.AdminId,
            CreatedAt = data.CreatedAt
        };

        context.CreditCards.Add(card);
        await context.SaveChangesAsync();

        return new CreditCardCreatedDto
        {
            Id = card.Id,
            LastFourDigits = card.LastFourDigits,
            ExpirationDate = card.ExpirationDate
        };
    }

    public async Task UpdateLimitAsync(int id, decimal newLimit)
    {
        var card = await context.CreditCards.FirstAsync(c => c.Id == id);
        card.CreditLimit = newLimit;
        await context.SaveChangesAsync();
    }

    public async Task CancelAsync(int id)
    {
        var card = await context.CreditCards.FirstAsync(c => c.Id == id);
        card.Status = CreditCardStatus.Cancelled;
        await context.SaveChangesAsync();
    }

    /// <summary>16 dígitos exactos (se permiten ceros a la izquierda; se guarda como texto) y únicos entre tarjetas.</summary>
    private async Task<string> GenerateUniqueNumberAsync()
    {
        for (var attempt = 0; attempt < MaxNumberAttempts; attempt++)
        {
            var digits = new char[16];
            for (var i = 0; i < digits.Length; i++)
                digits[i] = (char)('0' + RandomNumberGenerator.GetInt32(10));

            var number = new string(digits);
            if (!await context.CreditCards.AnyAsync(c => c.Number == number))
                return number;
        }

        throw new InvalidOperationException("No fue posible generar un número de tarjeta único.");
    }

    /// <summary>3 dígitos exactos (000-999).</summary>
    private static string GenerateCvc() => RandomNumberGenerator.GetInt32(1000).ToString("D3");

    private static string HashCvc(string cvc) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(cvc)));
}
