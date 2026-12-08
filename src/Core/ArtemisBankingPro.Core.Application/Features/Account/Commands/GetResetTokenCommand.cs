using ArtemisBankingPro.Core.Application.Interfaces.Services;
using FluentValidation;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Features.Account.Commands;

/// <summary>POST /account/get-reset-token</summary>
public record GetResetTokenCommand(string UserName) : IRequest;

public class GetResetTokenCommandValidator : AbstractValidator<GetResetTokenCommand>
{
    public GetResetTokenCommandValidator()
    {
        RuleFor(x => x.UserName).NotEmpty().WithMessage("El campo userName es obligatorio.");
    }
}

public class GetResetTokenCommandHandler(IApiAccountService accountService) : IRequestHandler<GetResetTokenCommand>
{
    public Task Handle(GetResetTokenCommand request, CancellationToken cancellationToken) =>
        accountService.RequestPasswordResetTokenAsync(request.UserName);
}
