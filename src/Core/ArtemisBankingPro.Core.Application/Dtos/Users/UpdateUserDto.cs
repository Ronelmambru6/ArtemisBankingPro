namespace ArtemisBankingPro.Core.Application.Dtos.Users;

public class UpdateUserDto
{
    public string Id { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Identification { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;

    /// <summary>Vacío = no cambiar la contraseña.</summary>
    public string? Password { get; set; }

    /// <summary>Solo para clientes. Se suma a la cuenta principal.</summary>
    public decimal? AdditionalAmount { get; set; }
}
