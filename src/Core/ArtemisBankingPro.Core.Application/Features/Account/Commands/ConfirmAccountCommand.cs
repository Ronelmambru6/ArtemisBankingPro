using ArtemisBankingPro.Core.Application.Interfaces.Services;
using FluentValidation;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Features.Account.Commands;

/// <summary>POST /account/confirm</summary>
public record ConfirmAccountCommand(string Token) : IRequest;

public class ConfirmAccountCommandValidator : AbstractValidator<ConfirmAccountCommand>
{
    public ConfirmAccountCommandValidator()
    {
        RuleFor(x => x.Token).NotEmpty().WithMessage("El campo token es obligatorio.");
    }
}

public class ConfirmAccountCommandHandler(IApiAccountService accountService) : IRequestHandler<ConfirmAccountCommand>
{
    public Task Handle(ConfirmAccountCommand request, CancellationToken cancellationToken) =>
        accountService.ConfirmAccountAsync(request.Token);
}
