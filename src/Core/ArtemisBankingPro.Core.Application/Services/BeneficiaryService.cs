using System.Text.RegularExpressions;
using ArtemisBankingPro.Core.Application.Dtos.Beneficiary;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Core.Application.Services;

public partial class BeneficiaryService(
    IBeneficiaryRepository beneficiaryRepository,
    ISavingsAccountRepository accountRepository,
    IUserService userService,
    ILogger<BeneficiaryService> logger) : IBeneficiaryService
{
    public const string AccountRequiredMessage = "El número de cuenta es requerido.";
    public const string AccountFormatMessage = "El número de cuenta debe contener exactamente 9 dígitos.";
    public const string InvalidAccountMessage = "El número de cuenta ingresado no corresponde a una cuenta válida.";
    public const string CancelledAccountMessage = "No puede agregar una cuenta cancelada como beneficiario.";
    public const string OwnAccountMessage =
        "No puede agregar una cuenta propia como beneficiario. Utilice la opción Transferencia para mover fondos entre sus cuentas.";
    public const string DuplicatedMessage = "Esta cuenta ya se encuentra registrada como beneficiario.";
    public const string AddedMessage = "Beneficiario agregado correctamente.";
    public const string RemovedMessage = "Beneficiario eliminado correctamente.";
    public const string NotFoundMessage = "El beneficiario seleccionado no existe.";

    [GeneratedRegex(@"^\d{9}$")]
    private static partial Regex NineDigits();

    public async Task<IReadOnlyList<BeneficiaryListItemDto>> GetBeneficiariesAsync(string clientId)
    {
        var beneficiaries = (await beneficiaryRepository.GetByUserAsync(clientId))
            .Where(b => b.SavingsAccount.Status == SavingsAccountStatus.Active)
            .ToList();

        var items = new List<BeneficiaryListItemDto>(beneficiaries.Count);
        foreach (var beneficiary in beneficiaries)
        {
            // El nombre y apellido se obtienen siempre del propietario actual de la cuenta.
            var owner = await userService.GetByIdAsync(beneficiary.SavingsAccount.UserId);
            items.Add(new BeneficiaryListItemDto
            {
                Id = beneficiary.Id,
                FirstName = owner?.FirstName ?? "—",
                LastName = owner?.LastName ?? "—",
                AccountNumber = beneficiary.SavingsAccount.Number
            });
        }

        return items;
    }

    public async Task<OperationResultDto> AddAsync(string clientId, string? accountNumber)
    {
        if (string.IsNullOrWhiteSpace(accountNumber))
            return OperationResultDto.Fail(AccountRequiredMessage);

        var number = accountNumber.Trim();
        if (!NineDigits().IsMatch(number))
            return OperationResultDto.Fail(AccountFormatMessage);

        var account = await accountRepository.GetByNumberAsync(number);
        if (account is null)
            return OperationResultDto.Fail(InvalidAccountMessage);

        if (account.Status != SavingsAccountStatus.Active)
            return OperationResultDto.Fail(CancelledAccountMessage);

        if (account.UserId == clientId)
            return OperationResultDto.Fail(OwnAccountMessage);

        if (await beneficiaryRepository.ExistsAsync(clientId, account.Id))
            return OperationResultDto.Fail(DuplicatedMessage);

        await beneficiaryRepository.AddAsync(new Beneficiary { UserId = clientId, SavingsAccountId = account.Id });

        logger.LogInformation("El cliente {ClientId} agregó como beneficiario la cuenta terminada en {LastFour}",
            clientId, LastFour(account.Number));

        return OperationResultDto.Ok(AddedMessage);
    }

    public async Task<OperationResultDto> RemoveAsync(string clientId, int beneficiaryId)
    {
        var beneficiary = await beneficiaryRepository.GetByIdAsync(beneficiaryId);

        // Cada cliente solo administra sus propios beneficiarios.
        if (beneficiary is null || beneficiary.UserId != clientId)
            return OperationResultDto.Fail(NotFoundMessage);

        await beneficiaryRepository.DeleteAsync(beneficiary);

        logger.LogInformation("El cliente {ClientId} eliminó el beneficiario {BeneficiaryId}", clientId, beneficiaryId);

        return OperationResultDto.Ok(RemovedMessage);
    }

    private static string LastFour(string number) => number.Length >= 4 ? number[^4..] : number;
}
