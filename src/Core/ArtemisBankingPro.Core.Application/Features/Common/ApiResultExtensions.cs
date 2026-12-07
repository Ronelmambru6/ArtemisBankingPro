using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Exceptions;

namespace ArtemisBankingPro.Core.Application.Features.Common;

/// <summary>
/// Convierte el resultado de un servicio de aplicación en excepciones que el manejador global
/// responde como Problem Details (404 si el recurso no existe, 400 en las demás reglas de negocio).
/// </summary>
public static class ApiResultExtensions
{
    public static T Unwrap<T>(this OperationResultDto<T> result, params string[] notFoundMessages)
    {
        result.EnsureSuccess(notFoundMessages);
        return result.Data!;
    }

    public static void EnsureSuccess(this OperationResultDto result, params string[] notFoundMessages)
    {
        if (result.Success)
            return;

        var error = result.Error ?? "La solicitud no pudo procesarse.";
        throw notFoundMessages.Contains(error) ? new NotFoundException(error) : new BusinessException(error);
    }

    public static PagedResultDto<TTarget> MapPage<TSource, TTarget>(
        this PagedResultDto<TSource> page, AutoMapper.IMapper mapper) => new()
    {
        Page = page.Page,
        PageSize = page.PageSize,
        TotalRecords = page.TotalRecords,
        Data = mapper.Map<List<TTarget>>(page.Data)
    };
}
