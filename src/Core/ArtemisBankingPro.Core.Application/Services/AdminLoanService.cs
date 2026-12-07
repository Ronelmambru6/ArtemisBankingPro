using System.Globalization;
using System.Net;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Email;
using ArtemisBankingPro.Core.Application.Dtos.Loan;
using ArtemisBankingPro.Core.Application.Dtos.SavingsAccounts;
using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Application.Helpers;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ArtemisBankingPro.Core.Application.Services;

public class AdminLoanService(
    ILoanManagementRepository repository,
    ISavingsAccountManagementRepository accountRepository,
    IDashboardRepository dashboardRepository,
    IUserService userService,
    IEmailService emailService,
    ILogger<AdminLoanService> logger) : IAdminLoanService
{
    public const int PageSize = 20;

    // Búsqueda
    public const string ClientNotFoundByIdMessage = "No existe un cliente registrado con esta cédula.";
    public const string ClientWithoutLoansMessage = "Este cliente no tiene préstamos registrados.";

    // Selección de cliente / asignación
    public const string SelectClientMessage = "Debe seleccionar un cliente para continuar.";
    public const string ClientNotFoundMessage = "El cliente seleccionado no existe.";
    public const string ClientInactiveMessage = "Solo se puede asignar préstamos a clientes activos.";
    public const string ClientHasActiveLoanMessage = "Este cliente ya tiene un préstamo activo asignado.";
    public const string InvalidTermMessage = "El plazo seleccionado no es válido.";
    public const string InvalidAmountMessage = "El monto a prestar debe ser mayor que cero.";
    public const string NegativeRateMessage = "La tasa de interés anual no puede ser negativa.";
    public const string NoPrincipalAccountMessage =
        "El cliente no tiene una cuenta de ahorro principal activa para recibir el desembolso del préstamo.";

    // Riesgo
    public const string AlreadyHighRiskMessage =
        "Este cliente se considera de alto riesgo, ya que su deuda actual supera el promedio del sistema.";
    public const string WillBecomeHighRiskMessage =
        "Asignar este préstamo convertirá al cliente en un cliente de alto riesgo, ya que su deuda superará el umbral promedio del sistema.";

    // Correos
    public const string LoanEmailFailedMessage =
        "El préstamo fue creado correctamente, pero no fue posible enviar el correo de notificación.";
    public const string RateEmailFailedMessage =
        "La tasa de interés fue modificada correctamente, pero no fue posible enviar el correo de notificación.";

    // Edición de tasa
    public const string LoanNotFoundMessage = "El préstamo seleccionado no existe.";
    public const string LoanNotActiveMessage = "Solo se puede modificar la tasa de interés de préstamos activos.";
    public const string RateRequiredMessage = "La tasa de interés anual es requerida.";
    public const string NoFutureInstallmentsMessage = "No existen cuotas futuras pendientes para recalcular.";

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    // ---------------- Listado ----------------

    public async Task<OperationResultDto<PagedResultDto<LoanListItemDto>>> SearchAsync(LoanSearchDto search, int page)
    {
        page = Math.Max(page, 1);
        string? userId = null;
        var byIdentification = !string.IsNullOrWhiteSpace(search.Identification);

        if (byIdentification)
        {
            var client = await userService.GetClientByIdentificationAsync(search.Identification!.Trim());
            if (client is null)
                return OperationResultDto<PagedResultDto<LoanListItemDto>>.Fail(ClientNotFoundByIdMessage);

            if (!await repository.UserHasLoansAsync(client.Id))
                return OperationResultDto<PagedResultDto<LoanListItemDto>>.Fail(ClientWithoutLoansMessage);

            userId = client.Id;
        }

        // Sin estado elegido: activos por defecto; si se busca por cédula, todos (activos primero).
        LoanStatus? status = search.Status switch
        {
            "Activos" => LoanStatus.Active,
            "Completados" => LoanStatus.Completed,
            "Todos" => null,
            _ => byIdentification ? null : LoanStatus.Active
        };

        // Con cédula y sin filtro de estado (o "Todos"): activos primero y luego completados.
        var activeFirst = byIdentification && status is null;

        var result = await repository.GetPagedAsync(userId, status, activeFirst, page, PageSize, DateTime.Now);
        await FillClientNamesAsync(result.Data);

        return OperationResultDto<PagedResultDto<LoanListItemDto>>.Ok(result);
    }

    // ---------------- Asignar préstamo ----------------

    public async Task<decimal> GetAverageDebtAsync()
    {
        var clientIds = await userService.GetActiveClientIdsAsync();
        if (clientIds.Count == 0)
            return 0m;

        var total = await dashboardRepository.GetTotalDebtAsync(clientIds);
        return total / clientIds.Count;
    }

    public async Task<IReadOnlyList<ClientWithDebtDto>> GetEligibleClientsAsync(string? identification)
    {
        var clients = await userService.GetActiveClientsAsync(identification?.Trim());
        if (clients.Count == 0)
            return [];

        var ids = clients.Select(c => c.Id).ToList();
        var withLoan = await repository.GetClientIdsWithActiveLoanAsync(ids);
        var debts = await accountRepository.GetDebtByClientAsync(ids);

        return clients
            .Where(c => !withLoan.Contains(c.Id))
            .Select(c => new ClientWithDebtDto
            {
                Id = c.Id,
                Identification = c.Identification,
                FullName = c.FullName,
                Email = c.Email,
                TotalDebt = debts.GetValueOrDefault(c.Id)
            })
            .ToList();
    }

    public async Task<OperationResultDto<UserDto>> ValidateClientForAssignmentAsync(string? clientId)
    {
        if (string.IsNullOrWhiteSpace(clientId))
            return OperationResultDto<UserDto>.Fail(SelectClientMessage);

        var client = await userService.GetByIdAsync(clientId);
        if (client is null || client.Role != nameof(Roles.Cliente))
            return OperationResultDto<UserDto>.Fail(ClientNotFoundMessage);

        if (!client.IsActive)
            return OperationResultDto<UserDto>.Fail(ClientInactiveMessage);

        if (await repository.HasActiveLoanAsync(client.Id))
            return OperationResultDto<UserDto>.Fail(ClientHasActiveLoanMessage);

        return OperationResultDto<UserDto>.Ok(client);
    }

    public async Task<OperationResultDto<LoanRiskDto>> EvaluateAssignmentAsync(AssignLoanDto dto)
    {
        var validation = await ValidateAssignmentAsync(dto);
        if (!validation.Success)
            return OperationResultDto<LoanRiskDto>.Fail(validation.Error!);

        var schedule = LoanCalculator.BuildSchedule(dto.Amount, dto.AnnualInterestRate, dto.TermInMonths, DateTime.Now);
        var totalToPay = LoanCalculator.TotalToPay(schedule);

        var average = await GetAverageDebtAsync();
        var debts = await accountRepository.GetDebtByClientAsync([dto.ClientId]);
        var current = debts.GetValueOrDefault(dto.ClientId);
        var projected = current + totalToPay;

        var risk = new LoanRiskDto { AverageDebt = average, CurrentDebt = current, ProjectedDebt = projected };

        if (current > average)
        {
            risk.Level = LoanRiskLevel.AlreadyHighRisk;
            risk.Message = AlreadyHighRiskMessage;
        }
        else if (projected > average)
        {
            risk.Level = LoanRiskLevel.WillBecomeHighRisk;
            risk.Message = WillBecomeHighRiskMessage;
        }
        else
        {
            risk.Level = LoanRiskLevel.None;
        }

        return OperationResultDto<LoanRiskDto>.Ok(risk);
    }

    public async Task<OperationResultDto> AssignAsync(AssignLoanDto dto, string adminId)
    {
        var validation = await ValidateAssignmentAsync(dto);
        if (!validation.Success)
            return OperationResultDto.Fail(validation.Error!);

        var client = validation.Data!;
        var now = DateTime.Now;
        var schedule = LoanCalculator.BuildSchedule(dto.Amount, dto.AnnualInterestRate, dto.TermInMonths, now);

        var created = await repository.CreateWithDisbursementAsync(new NewLoanDto
        {
            ClientId = dto.ClientId,
            AdminId = adminId,
            Amount = dto.Amount,
            TermInMonths = dto.TermInMonths,
            AnnualInterestRate = dto.AnnualInterestRate,
            CreatedAt = now,
            Schedule = schedule
        });

        if (created is null)
            return OperationResultDto.Fail(NoPrincipalAccountMessage);

        created.MonthlyPayment = schedule[0].Amount;

        logger.LogInformation(
            "Préstamo {LoanNumber} asignado al cliente {ClientId} por {AdminId}. Monto {Amount}, plazo {Term} meses, tasa {Rate}%, cuota {Payment}",
            created.Number, dto.ClientId, adminId, dto.Amount, dto.TermInMonths, dto.AnnualInterestRate, created.MonthlyPayment);

        var message = $"Préstamo {created.Number} asignado correctamente.";

        try
        {
            await emailService.SendAsync(BuildApprovalEmail(client, dto, created));
        }
        catch (Exception ex)
        {
            // El préstamo ya está creado: no se revierte. Solo se registra el error y se informa.
            logger.LogError(ex, "No se pudo enviar el correo de aprobación del préstamo {LoanNumber}", created.Number);
            return new OperationResultDto { Success = true, Message = message, Error = LoanEmailFailedMessage };
        }

        return OperationResultDto.Ok(message);
    }

    // ---------------- Detalles ----------------

    public async Task<OperationResultDto<LoanDetailDto>> GetDetailAsync(int id)
    {
        var loan = await repository.GetByIdAsync(id, DateTime.Now);
        if (loan is null)
            return OperationResultDto<LoanDetailDto>.Fail(LoanNotFoundMessage);

        await FillClientNamesAsync([loan]);

        return OperationResultDto<LoanDetailDto>.Ok(new LoanDetailDto
        {
            Loan = loan,
            Installments = await repository.GetInstallmentsAsync(id)
        });
    }

    // ---------------- Editar tasa ----------------

    public async Task<OperationResultDto<LoanListItemDto>> GetForRateEditAsync(int id)
    {
        var loan = await repository.GetByIdAsync(id, DateTime.Now);
        if (loan is null)
            return OperationResultDto<LoanListItemDto>.Fail(LoanNotFoundMessage);
        if (loan.Status != LoanStatus.Active)
            return OperationResultDto<LoanListItemDto>.Fail(LoanNotActiveMessage);

        await FillClientNamesAsync([loan]);
        return OperationResultDto<LoanListItemDto>.Ok(loan);
    }

    public async Task<OperationResultDto> UpdateRateAsync(int id, decimal? newRate)
    {
        var check = await GetForRateEditAsync(id);
        if (!check.Success)
            return OperationResultDto.Fail(check.Error!);

        if (newRate is null)
            return OperationResultDto.Fail(RateRequiredMessage);
        if (newRate < 0)
            return OperationResultDto.Fail(NegativeRateMessage);

        var loan = check.Data!;
        var today = DateTime.Now;

        // Solo se recalculan las cuotas futuras pendientes. Pagadas, vencidas, parciales y del día de hoy no se tocan.
        var future = await repository.GetFuturePendingInstallmentsAsync(id, today);
        if (future.Count == 0)
            return OperationResultDto.Fail(NoFutureInstallmentsMessage);

        // El capital que falta por amortizar en esas cuotas es la suma de sus partes de capital.
        var remainingPrincipal = future.Sum(i => i.PrincipalAmount);
        var recalculated = LoanCalculator.BuildSchedule(remainingPrincipal, newRate.Value, future.Select(i => i.DueDate).ToList());

        var updates = future
            .Select((installment, index) => new InstallmentRecalcDto
            {
                Id = installment.Id,
                Amount = recalculated[index].Amount,
                InterestAmount = recalculated[index].InterestAmount,
                PrincipalAmount = recalculated[index].PrincipalAmount
            })
            .ToList();

        var previousRate = loan.AnnualInterestRate;
        await repository.ApplyRateChangeAsync(id, newRate.Value, updates);

        logger.LogInformation(
            "Tasa del préstamo {LoanNumber} modificada de {PreviousRate}% a {NewRate}%. Cuotas recalculadas: {Count}",
            loan.Number, previousRate, newRate.Value, updates.Count);

        var message = $"Tasa de interés del préstamo {loan.Number} actualizada correctamente.";

        try
        {
            var client = await userService.GetByIdAsync(loan.UserId);
            if (client is not null)
                await emailService.SendAsync(BuildRateEmail(client, loan.Number, newRate.Value, recalculated[0].Amount, future[0].DueDate));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar el correo de actualización de tasa del préstamo {LoanNumber}", loan.Number);
            return new OperationResultDto { Success = true, Message = message, Error = RateEmailFailedMessage };
        }

        return OperationResultDto.Ok(message);
    }

    // ---------------- Auxiliares ----------------

    /// <summary>Cliente existente, activo y sin préstamo activo + datos del formulario + cuenta principal activa.</summary>
    private async Task<OperationResultDto<UserDto>> ValidateAssignmentAsync(AssignLoanDto dto)
    {
        var client = await ValidateClientForAssignmentAsync(dto.ClientId);
        if (!client.Success)
            return client;

        if (!LoanCalculator.IsValidTerm(dto.TermInMonths))
            return OperationResultDto<UserDto>.Fail(InvalidTermMessage);

        if (dto.Amount <= 0)
            return OperationResultDto<UserDto>.Fail(InvalidAmountMessage);

        if (dto.AnnualInterestRate < 0)
            return OperationResultDto<UserDto>.Fail(NegativeRateMessage);

        if (!await accountRepository.HasActivePrincipalAsync(dto.ClientId))
            return OperationResultDto<UserDto>.Fail(NoPrincipalAccountMessage);

        return client;
    }

    private async Task FillClientNamesAsync(IReadOnlyCollection<LoanListItemDto> loans)
    {
        if (loans.Count == 0)
            return;

        var names = await userService.GetFullNamesAsync(loans.Select(l => l.UserId).Distinct().ToList());
        foreach (var loan in loans)
            loan.ClientName = names.GetValueOrDefault(loan.UserId) ?? "—";
    }

    private static string Money(decimal value) => value.ToString("N2", Culture);

    private static EmailRequestDto BuildApprovalEmail(UserDto client, AssignLoanDto dto, LoanCreatedDto loan) => new()
    {
        To = client.Email,
        Subject = "Préstamo aprobado",
        Body = $"""
            <p>Hola {WebUtility.HtmlEncode(client.FullName)},</p>
            <p>Su préstamo ha sido aprobado correctamente.</p>
            <p>
                Número de préstamo: {loan.Number}<br />
                Monto aprobado: RD${Money(dto.Amount)}<br />
                Plazo: {dto.TermInMonths} meses<br />
                Tasa de interés anual: {dto.AnnualInterestRate.ToString("0.##", Culture)}%<br />
                Cuota mensual: RD${Money(loan.MonthlyPayment)}
            </p>
            <p>El monto aprobado ha sido depositado en su cuenta de ahorro principal.</p>
            """
    };

    private static EmailRequestDto BuildRateEmail(
        UserDto client, string loanNumber, decimal newRate, decimal nextPayment, DateTime nextDueDate) => new()
    {
        To = client.Email,
        Subject = "Actualización de tasa de interés de préstamo",
        Body = $"""
            <p>Hola {WebUtility.HtmlEncode(client.FullName)},</p>
            <p>La tasa de interés de su préstamo {loanNumber} ha sido actualizada.</p>
            <p>
                Nueva tasa de interés anual: {newRate.ToString("0.##", Culture)}%<br />
                Nuevo valor de la próxima cuota: RD${Money(nextPayment)}<br />
                Fecha de vencimiento de la próxima cuota: {nextDueDate:dd/MM/yyyy}
            </p>
            <p>Esta modificación aplica únicamente a las cuotas futuras pendientes.</p>
            """
    };
}
