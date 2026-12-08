using ArtemisBankingPro.Core.Application.Dtos.HermesPay;
using ArtemisBankingPro.Core.Application.Exceptions;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;

namespace ArtemisBankingPro.Core.Application.Features.HermesPay;

/// <summary>Reglas de acceso comunes de Hermes Pay según el rol del usuario autenticado.</summary>
internal static class HermesPayCommerceResolver
{
    public const string CommerceNotFoundMessage = "El comercio indicado no existe.";
    public const string NoAssociatedCommerceMessage = "El usuario autenticado no tiene un comercio asociado.";
    public const string InactiveCommerceMessage = "El comercio se encuentra inactivo.";

    /// <summary>
    /// Administrador: usa el commerceId de la URL. Comercio: ignora la URL y usa el comercio de su usuario (JWT).
    /// </summary>
    public static async Task<HermesCommerceDto> ResolveAsync(
        IHermesPayRepository repository, bool isAdministrator, string userId, int commerceId)
    {
        HermesCommerceDto? commerce;

        if (isAdministrator)
        {
            commerce = await repository.GetCommerceByIdAsync(commerceId)
                       ?? throw new NotFoundException(CommerceNotFoundMessage);
        }
        else
        {
            commerce = await repository.GetCommerceByUserIdAsync(userId)
                       ?? throw new ForbiddenException(NoAssociatedCommerceMessage);
        }

        if (!commerce.IsActive)
            throw new BusinessException(InactiveCommerceMessage);

        return commerce;
    }
}
