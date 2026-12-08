using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class CommerceUserRepository(ApplicationContext context) : ICommerceUserRepository
{
    public Task<CommerceInfoDto?> GetByIdAsync(int commerceId) =>
        context.Commerces.AsNoTracking()
            .Where(c => c.Id == commerceId)
            .Select(c => new CommerceInfoDto(c.Id, c.Name, c.UserId))
            .FirstOrDefaultAsync();

    public async Task<IReadOnlyDictionary<string, CommerceInfoDto>> GetByUserIdsAsync(IReadOnlyCollection<string> userIds)
    {
        if (userIds.Count == 0)
            return new Dictionary<string, CommerceInfoDto>();

        return await context.Commerces.AsNoTracking()
            .Where(c => c.UserId != null && userIds.Contains(c.UserId))
            .ToDictionaryAsync(c => c.UserId!, c => new CommerceInfoDto(c.Id, c.Name, c.UserId));
    }

    public async Task AssignUserAsync(int commerceId, string userId)
    {
        var commerce = await context.Commerces.FirstAsync(c => c.Id == commerceId);
        if (commerce.UserId is not null)
            throw new InvalidOperationException("El comercio ya tiene un usuario asociado.");

        commerce.UserId = userId; // El índice único filtrado impide asociar dos usuarios
        await context.SaveChangesAsync();
    }
}
