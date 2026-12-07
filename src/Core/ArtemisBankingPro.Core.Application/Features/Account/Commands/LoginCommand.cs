using ArtemisBankingPro.Core.Application.Dtos.Account;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using FluentValidation;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Features.Account.Commands;

/// <summary>POST /account/login</summary>
public record LoginCommand(string UserName, string Password) : IRequest<JwtResponseDto>;

public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.UserName).NotEmpty().WithMessage("El campo userName es obligatorio.");
        RuleFor(x => x.Password).NotEmpty().WithMessage("El campo password es obligatorio.");
    }
}

public class LoginCommandHandler(IApiAccountService accountService) : IRequestHandler<LoginCommand, JwtResponseDto>
{
    public async Task<JwtResponseDto> Handle(LoginCommand request, CancellationToken cancellationToken) =>
        new() { Jwt = await accountService.LoginAsync(request.UserName, request.Password) };
}
