using ArtemisBankingPro.Core.Application.Dtos.Commerces;
using ArtemisBankingPro.Core.Application.Features.Common;

namespace ArtemisBankingPro.Core.Application.Features.Commerces;

internal static class CommerceFeatureHelpers
{
    public static ApiCommerceDataDto ToData(CommerceRequest body) => new()
    {
        Name = body.Name!.Trim(),
        Description = string.IsNullOrWhiteSpace(body.Description) ? null : body.Description.Trim(),
        Email = body.Email!.Trim(),
        PhoneNumber = body.PhoneNumber!.Trim(),
        Rnc = body.Rnc!.Trim()
    };

    public static FeatureResult<T> Conflict<T>(ApiCommerceConflict conflict, bool isUpdate) => conflict switch
    {
        ApiCommerceConflict.Rnc => FeatureResult<T>.Fail(FeatureErrorType.Conflict,
            isUpdate ? "El RNC pertenece a otro comercio." : "Ya existe un comercio con el mismo RNC."),
        _ => FeatureResult<T>.Fail(FeatureErrorType.Conflict,
            isUpdate ? "El correo electrónico pertenece a otro comercio." : "Ya existe un comercio con el mismo correo electrónico.")
    };
}
