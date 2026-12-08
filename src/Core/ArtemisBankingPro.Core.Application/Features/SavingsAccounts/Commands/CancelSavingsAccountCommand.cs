using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Services;
using MediatR;
using System.Text.Json.Serialization;

namespace ArtemisBankingPro.Core.Application.Features.SavingsAccounts.Commands;

/// <summary>PATCH /api/savings-account/{accountNumber}/cancel</summary>
public record CancelSavingsAccountCommand(string AccountNumber) : IRequest
{
    /// <summary>Administrador autenticado (lo asigna el controlador desde el JWT).</summary>
    [JsonIgnore]
    public string AdminId { get; init; } = string.Empty;
}

public class CancelSavingsAccountCommandHandler(IAdminSavingsAccountService service)
    : IRequestHandler<CancelSavingsAccountCommand>
{
    public async Task Handle(CancelSavingsAccountCommand request, CancellationToken cancellationToken) =>
        (await service.CancelByNumberAsync(request.AccountNumber, request.AdminId))
            .EnsureSuccess(AdminSavingsAccountService.AccountNotFoundMessage);
}
