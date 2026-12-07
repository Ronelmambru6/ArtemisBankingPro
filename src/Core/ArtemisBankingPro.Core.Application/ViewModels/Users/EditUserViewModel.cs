using System.ComponentModel.DataAnnotations;

namespace ArtemisBankingPro.Core.Application.ViewModels.Users;

public class EditUserViewModel : IValidatableObject
{
    [Required]
    public string Id { get; set; } = string.Empty;

    /// <summary>Solo se muestra; el tipo de usuario no se puede modificar.</summary>
    public string Role { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es requerido.")]
    [StringLength(100)]
    [Display(Name = "Nombre")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "El apellido es requerido.")]
    [StringLength(100)]
    [Display(Name = "Apellido")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "La cédula es requerida.")]
    [StringLength(20)]
    [Display(Name = "Cédula")]
    public string Identification { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo electrónico es requerido.")]
    [EmailAddress(ErrorMessage = "El correo electrónico debe tener un formato válido.")]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre de usuario es requerido.")]
    [Display(Name = "Nombre de usuario")]
    public string UserName { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string? Password { get; set; }

    [DataType(DataType.Password)]
    [Display(Name = "Confirmar contraseña")]
    public string? ConfirmPassword { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "El monto adicional no puede ser negativo.")]
    [Display(Name = "Monto adicional")]
    public decimal? AdditionalAmount { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrEmpty(Password))
            yield break;

        if (string.IsNullOrEmpty(ConfirmPassword))
            yield return new ValidationResult("Debe confirmar la nueva contraseña.", [nameof(ConfirmPassword)]);
        else if (Password != ConfirmPassword)
            yield return new ValidationResult(
                "La contraseña y la confirmación de contraseña deben coincidir.", [nameof(ConfirmPassword)]);
    }
}
