using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Dtos.Dashboard;
using ArtemisBankingPro.Core.Application.Dtos.Users;
using ArtemisBankingPro.Core.Application.Interfaces.Services;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Identity.Contexts;
using ArtemisBankingPro.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Identity.Services;

public class UserService(
    UserManager<AppUser> userManager,
    IdentityContext context,
    UserActionTokenService tokenService) : IUserService
{
    // Crear usuario
    public const string IdentificationTakenMessage = "Ya existe un usuario registrado con esta cédula.";
    public const string EmailTakenMessage = "Ya existe un usuario registrado con este correo electrónico.";
    public const string UserNameTakenMessage = "Ya existe un usuario registrado con este nombre de usuario.";

    // Editar usuario
    public const string UserNotFoundMessage = "El usuario seleccionado no existe.";
    public const string IdentificationTakenByOtherMessage = "Ya existe otro usuario registrado con esta cédula.";
    public const string EmailTakenByOtherMessage = "Ya existe otro usuario registrado con este correo electrónico.";
    public const string UserNameTakenByOtherMessage = "Ya existe otro usuario registrado con este nombre de usuario.";

    private static readonly string CommerceRole = nameof(Roles.Comercio);

    // ---------------- Dashboard (#11) ----------------

    public async Task<ClientStatusCountDto> CountClientsByStatusAsync()
    {
        var clients = await userManager.GetUsersInRoleAsync(nameof(Roles.Cliente));
        return new ClientStatusCountDto
        {
            Active = clients.Count(u => u.IsActive),
            Inactive = clients.Count(u => !u.IsActive)
        };
    }

    public async Task<IReadOnlyList<string>> GetActiveClientIdsAsync()
    {
        var clients = await userManager.GetUsersInRoleAsync(nameof(Roles.Cliente));
        return clients.Where(u => u.IsActive).Select(u => u.Id).ToList();
    }

    // ---------------- Gestión de usuarios (#12) ----------------

    public async Task<PagedResultDto<UserDto>> GetWebUsersAsync(string? role, int page, int pageSize)
    {
        var query =
            from user in context.Users.AsNoTracking()
            join userRole in context.UserRoles on user.Id equals userRole.UserId
            join r in context.Roles on userRole.RoleId equals r.Id
            where r.Name != CommerceRole
            select new { User = user, Role = r.Name! };

        if (!string.IsNullOrWhiteSpace(role))
            query = query.Where(x => x.Role == role);

        var total = await query.CountAsync();

        var data = await query
            .OrderByDescending(x => x.User.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new UserDto
            {
                Id = x.User.Id,
                UserName = x.User.UserName!,
                FirstName = x.User.FirstName,
                LastName = x.User.LastName,
                Identification = x.User.Identification,
                Email = x.User.Email!,
                Role = x.Role,
                IsActive = x.User.IsActive,
                CreatedAt = x.User.CreatedAt
            })
            .ToListAsync();

        return new PagedResultDto<UserDto>
        {
            Page = page,
            PageSize = pageSize,
            TotalRecords = total,
            Data = data
        };
    }

    public async Task<UserDto?> GetByIdAsync(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
            return null;

        var roles = await userManager.GetRolesAsync(user);
        return ToDto(user, roles.FirstOrDefault() ?? string.Empty);
    }

    public async Task<OperationResultDto<string>> CreateAsync(CreateUserDto dto)
    {
        var identification = dto.Identification.Trim();

        if (await context.Users.AnyAsync(u => u.Identification == identification))
            return OperationResultDto<string>.Fail(IdentificationTakenMessage);
        if (await userManager.FindByEmailAsync(dto.Email) is not null)
            return OperationResultDto<string>.Fail(EmailTakenMessage);
        if (await userManager.FindByNameAsync(dto.UserName) is not null)
            return OperationResultDto<string>.Fail(UserNameTakenMessage);

        var user = new AppUser
        {
            UserName = dto.UserName.Trim(),
            Email = dto.Email.Trim(),
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            Identification = identification,
            IsActive = false // Todo usuario creado desde el sistema inicia inactivo
        };

        var result = await userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            return OperationResultDto<string>.Fail(JoinErrors(result));

        var roleResult = await userManager.AddToRoleAsync(user, dto.Role);
        if (!roleResult.Succeeded)
        {
            await userManager.DeleteAsync(user);
            return OperationResultDto<string>.Fail(JoinErrors(roleResult));
        }

        return OperationResultDto<string>.Ok(user.Id);
    }

    public async Task<OperationResultDto> UpdateAsync(UpdateUserDto dto)
    {
        var user = await userManager.FindByIdAsync(dto.Id);
        if (user is null)
            return OperationResultDto.Fail(UserNotFoundMessage);

        var identification = dto.Identification.Trim();
        var normalizedEmail = userManager.NormalizeEmail(dto.Email.Trim());
        var normalizedUserName = userManager.NormalizeName(dto.UserName.Trim());

        if (await context.Users.AnyAsync(u => u.Id != user.Id && u.Identification == identification))
            return OperationResultDto.Fail(IdentificationTakenByOtherMessage);
        if (await context.Users.AnyAsync(u => u.Id != user.Id && u.NormalizedEmail == normalizedEmail))
            return OperationResultDto.Fail(EmailTakenByOtherMessage);
        if (await context.Users.AnyAsync(u => u.Id != user.Id && u.NormalizedUserName == normalizedUserName))
            return OperationResultDto.Fail(UserNameTakenByOtherMessage);

        // Validar la contraseña ANTES de guardar, para no dejar cambios a medias.
        var changePassword = !string.IsNullOrEmpty(dto.Password);
        if (changePassword)
        {
            foreach (var validator in userManager.PasswordValidators)
            {
                var check = await validator.ValidateAsync(userManager, user, dto.Password!);
                if (!check.Succeeded)
                    return OperationResultDto.Fail(JoinErrors(check));
            }
        }

        user.FirstName = dto.FirstName.Trim();
        user.LastName = dto.LastName.Trim();
        user.Identification = identification;
        user.Email = dto.Email.Trim();
        user.UserName = dto.UserName.Trim();

        var update = await userManager.UpdateAsync(user); // Actualiza también los campos normalizados
        if (!update.Succeeded)
            return OperationResultDto.Fail(JoinErrors(update));

        // Contraseña vacía = no se modifica.
        if (changePassword)
        {
            var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
            var reset = await userManager.ResetPasswordAsync(user, resetToken, dto.Password!);
            if (!reset.Succeeded)
                return OperationResultDto.Fail(JoinErrors(reset));
        }

        return OperationResultDto.Ok();
    }

    public async Task<OperationResultDto> SetActiveAsync(string id, bool isActive)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
            return OperationResultDto.Fail(UserNotFoundMessage);

        user.IsActive = isActive;
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return OperationResultDto.Fail(JoinErrors(result));

        // Al inactivar, se invalidan las sesiones abiertas del usuario.
        if (!isActive)
            await userManager.UpdateSecurityStampAsync(user);

        return OperationResultDto.Ok();
    }

    public async Task DeleteAsync(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is not null)
            await userManager.DeleteAsync(user);
    }

    public async Task<string> CreateActivationTokenAsync(string userId)
    {
        var token = await tokenService.CreateAsync(userId, UserTokenType.AccountActivation);
        await tokenService.SaveChangesAsync();
        return token;
    }

    // ---------------- Cuentas de ahorro (#15) y productos ----------------

    public async Task<UserDto?> GetClientByIdentificationAsync(string identification)
    {
        var user = await ClientsQuery().FirstOrDefaultAsync(u => u.Identification == identification);
        return user is null ? null : ToDto(user, ClientRole);
    }

    public async Task<IReadOnlyList<UserDto>> GetActiveClientsAsync(string? identification)
    {
        var query = ClientsQuery().Where(u => u.IsActive);
        if (!string.IsNullOrWhiteSpace(identification))
            query = query.Where(u => u.Identification.Contains(identification));

        var users = await query
            .OrderBy(u => u.FirstName).ThenBy(u => u.LastName)
            .ToListAsync();

        return users.Select(u => ToDto(u, ClientRole)).ToList();
    }

    public async Task<IReadOnlyDictionary<string, string>> GetFullNamesAsync(IReadOnlyCollection<string> userIds)
    {
        if (userIds.Count == 0)
            return new Dictionary<string, string>();

        return await context.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FirstName + " " + u.LastName);
    }

    // ---------------- API: Gestión de usuarios (#24) ----------------

    public async Task<PagedResultDto<UserDto>> GetCommerceUsersAsync(int page, int pageSize)
    {
        var query =
            from user in context.Users.AsNoTracking()
            join userRole in context.UserRoles on user.Id equals userRole.UserId
            join role in context.Roles on userRole.RoleId equals role.Id
            where role.Name == CommerceRole
            select user;

        var total = await query.CountAsync();
        var users = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResultDto<UserDto>
        {
            Page = page,
            PageSize = pageSize,
            TotalRecords = total,
            Data = users.Select(u => ToDto(u, CommerceRole)).ToList()
        };
    }

    public async Task<UserConflict> FindConflictAsync(string identification, string email, string userName, string? excludeUserId)
    {
        var id = identification.Trim();
        var normalizedEmail = userManager.NormalizeEmail(email.Trim());
        var normalizedUserName = userManager.NormalizeName(userName.Trim());
        var others = context.Users.AsNoTracking().Where(u => excludeUserId == null || u.Id != excludeUserId);

        if (await others.AnyAsync(u => u.Identification == id)) return UserConflict.Identification;
        if (await others.AnyAsync(u => u.NormalizedEmail == normalizedEmail)) return UserConflict.Email;
        if (await others.AnyAsync(u => u.NormalizedUserName == normalizedUserName)) return UserConflict.UserName;
        return UserConflict.None;
    }

    private static readonly string ClientRole = nameof(Roles.Cliente);

    private IQueryable<AppUser> ClientsQuery() =>
        from user in context.Users.AsNoTracking()
        join userRole in context.UserRoles on user.Id equals userRole.UserId
        join role in context.Roles on userRole.RoleId equals role.Id
        where role.Name == ClientRole
        select user;

    private static UserDto ToDto(AppUser user, string role) => new()
    {
        Id = user.Id,
        UserName = user.UserName ?? string.Empty,
        FirstName = user.FirstName,
        LastName = user.LastName,
        Identification = user.Identification,
        Email = user.Email ?? string.Empty,
        Role = role,
        IsActive = user.IsActive,
        CreatedAt = user.CreatedAt
    };

    private static string JoinErrors(IdentityResult result) =>
        string.Join(" ", result.Errors.Select(e => e.Description));
}
