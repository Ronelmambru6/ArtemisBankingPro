using ArtemisBankingPro.Core.Application.Features.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Application.Services;
using MediatR;

namespace ArtemisBankingPro.Core.Application.Features.CreditCards.Commands;

/// <summary>PATCH /api/credit-card/{id}/cancel</summary>
public record CancelCreditCardCommand(int Id) : IRequest;

public class CancelCreditCardCommandHandler(IAdminCreditCardService service) : IRequestHandler<CancelCreditCardCommand>
{
    public async Task Handle(CancelCreditCardCommand request, CancellationToken cancellationToken) =>
        (await service.CancelAsync(request.Id)).EnsureSuccess(AdminCreditCardService.CardNotFoundMessage);
}
