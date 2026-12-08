using System.Text.Json.Serialization;
using ArtemisBankingPro.Core.Application.Dtos.Api;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Services;
using AutoMapper;
using FluentValidation;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Features.SavingsAccounts.Commands;

/// <summary>POST /api/savings-account (solo cuentas secundarias).</summary>
public record AssignSavingsAccountCommand(string? ClientId, decimal? InitialBalance) : IRequest<SavingsAccountApiDto>
{
    /// <summary>Administrador autenticado (lo asigna el controlador desde el JWT; no viene en el body).</summary>
    [JsonIgnore]
    public string AdminId { get; init; } = string.Empty;
}

public class AssignSavingsAccountCommandValidator : AbstractValidator<AssignSavingsAccountCommand>
{
    public AssignSavingsAccountCommandValidator()
    {
        RuleFor(x => x.ClientId).NotEmpty().WithMessage("El campo clientId es obligatorio.");
        RuleFor(x => x.InitialBalance).NotNull().WithMessage("El campo initialBalance es obligatorio.")
            .GreaterThanOrEqualTo(0).WithMessage("El balance inicial no puede ser negativo.");
    }
}

public class AssignSavingsAccountCommandHandler(IAdminSavingsAccountService service, IMapper mapper)
    : IRequestHandler<AssignSavingsAccountCommand, SavingsAccountApiDto>
{
    public async Task<SavingsAccountApiDto> Handle(AssignSavingsAccountCommand request, CancellationToken cancellationToken)
    {
        var result = await service.AssignSecondaryForApiAsync(request.ClientId, request.InitialBalance, request.AdminId);
        return mapper.Map<SavingsAccountApiDto>(result.Unwrap(AdminSavingsAccountService.ClientNotFoundMessage));
    }
}
