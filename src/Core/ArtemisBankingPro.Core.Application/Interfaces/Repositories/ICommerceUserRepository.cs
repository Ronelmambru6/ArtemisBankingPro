namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

public record CommerceInfoDto(int Id, string Name, string? UserId);

/// <summary>Relación comercio ↔ usuario Comercio. El #27 (Gestión de comercios) puede ampliarlo.</summary>
public interface ICommerceUserRepository
{
    Task<CommerceInfoDto?> GetByIdAsync(int commerceId);
    Task<IReadOnlyDictionary<string, CommerceInfoDto>> GetByUserIdsAsync(IReadOnlyCollection<string> userIds);
    Task AssignUserAsync(int commerceId, string userId);
}
