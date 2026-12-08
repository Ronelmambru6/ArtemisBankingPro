using ArtemisBankingPro.Core.Application.Interfaces.Services;
using FluentValidation;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Features.Account.Commands;

/// <summary>POST /account/reset-password</summary>
public record ResetPasswordCommand(string UserId, string Token, string Password, string ConfirmPassword) : IRequest;

public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty().WithMessage("El campo userId es obligatorio.");
        RuleFor(x => x.Token).NotEmpty().WithMessage("El campo token es obligatorio.");
        RuleFor(x => x.Password).NotEmpty().WithMessage("El campo password es obligatorio.");
        RuleFor(x => x.ConfirmPassword).NotEmpty().WithMessage("El campo confirmPassword es obligatorio.");
        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.Password)
            .When(x => !string.IsNullOrEmpty(x.Password) && !string.IsNullOrEmpty(x.ConfirmPassword))
            .WithMessage("La contraseña y la confirmación de contraseña deben coincidir.");
    }
}

public class ResetPasswordCommandHandler(IApiAccountService accountService) : IRequestHandler<ResetPasswordCommand>
{
    public Task Handle(ResetPasswordCommand request, CancellationToken cancellationToken) =>
        accountService.ResetPasswordAsync(request.UserId, request.Token, request.Password);
}
