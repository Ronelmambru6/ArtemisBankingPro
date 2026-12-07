using ArtemisBankingPro.Core.Application.Dtos.Api;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Services;
using AutoMapper;
using FluentValidation;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Features.SavingsAccounts.Queries;

/// <summary>GET /api/savings-account/{accountNumber}/transactions</summary>
public record GetAccountTransactionsQuery(string AccountNumber, int Page = 1, int PageSize = 20)
    : IRequest<SavingsAccountTransactionsApiDto>;

public class GetAccountTransactionsQueryValidator : AbstractValidator<GetAccountTransactionsQuery>
{
    public GetAccountTransactionsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThan(0).WithMessage("El parámetro page debe ser mayor que cero.");
        RuleFor(x => x.PageSize).GreaterThan(0).WithMessage("El parámetro pageSize debe ser mayor que cero.")
            .LessThanOrEqualTo(20).WithMessage("El valor máximo permitido para pageSize es 20.");
    }
}

public class GetAccountTransactionsQueryHandler(IAdminSavingsAccountService service, IMapper mapper)
    : IRequestHandler<GetAccountTransactionsQuery, SavingsAccountTransactionsApiDto>
{
    public async Task<SavingsAccountTransactionsApiDto> Handle(GetAccountTransactionsQuery request, CancellationToken cancellationToken)
    {
        var data = (await service.GetTransactionsPageAsync(request.AccountNumber, request.Page, request.PageSize))
            .Unwrap(AdminSavingsAccountService.AccountNotFoundMessage);

        var account = mapper.Map<SavingsAccountApiDto>(data.Account);

        return new SavingsAccountTransactionsApiDto
        {
            AccountNumber = account.AccountNumber,
            ClientFullName = account.ClientFullName,
            Balance = account.Balance,
            Type = account.Type,
            Status = account.Status,
            Transactions = data.Transactions.MapPage<AccountTransactionDto, AccountTransactionApiDto>(mapper)
        };
    }
}
