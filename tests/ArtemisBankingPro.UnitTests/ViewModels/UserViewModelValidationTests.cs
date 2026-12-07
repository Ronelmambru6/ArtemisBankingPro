using System.ComponentModel.DataAnnotations;
using ArtemisBankingPro.Core.Application.ViewModels.Users;
using Xunit;

namespace ArtemisBankingPro.UnitTests.ViewModels;

public class UserViewModelValidationTests
{
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    private static CreateUserViewModel ValidCreate() => new()
    {
        FirstName = "Ana",
        LastName = "Pérez",
        Identification = "00100000050",
        Email = "ana@test.com",
        UserName = "ana",
        Password = "123Pa$$word!",
        ConfirmPassword = "123Pa$$word!",
        Role = "Cliente",
        InitialAmount = 0m
    };

    [Fact]
    public void Create_DatosValidos_NoTieneErrores()
    {
        Assert.Empty(Validate(ValidCreate()));
    }

    [Fact]
    public void Create_RolNoPermitido_DevuelveMensaje()
    {
        var model = ValidCreate();
        model.Role = "Comercio";

        Assert.Contains(Validate(model), r => r.ErrorMessage == "El tipo de usuario debe ser Administrador, Cajero o Cliente.");
    }

    [Fact]
    public void Create_MontoInicialNegativo_DevuelveMensaje()
    {
        var model = ValidCreate();
        model.InitialAmount = -1m;

        Assert.Contains(Validate(model), r => r.ErrorMessage == "El monto inicial no puede ser negativo.");
    }

    [Fact]
    public void Create_ContrasenasDistintas_DevuelveMensaje()
    {
        var model = ValidCreate();
        model.ConfirmPassword = "otra";

        Assert.Contains(Validate(model), r => r.ErrorMessage == "La contraseña y la confirmación de contraseña deben coincidir.");
    }

    [Fact]
    public void Create_CorreoInvalido_DevuelveMensaje()
    {
        var model = ValidCreate();
        model.Email = "no-es-correo";

        Assert.Contains(Validate(model), r => r.ErrorMessage == "El correo electrónico debe tener un formato válido.");
    }

    private static EditUserViewModel ValidEdit() => new()
    {
        Id = "u1",
        Role = "Cliente",
        FirstName = "Ana",
        LastName = "Pérez",
        Identification = "00100000050",
        Email = "ana@test.com",
        UserName = "ana"
    };

    [Fact]
    public void Edit_SinContrasena_NoExigeConfirmacion()
    {
        Assert.Empty(Validate(ValidEdit()));
    }

    [Fact]
    public void Edit_ContrasenaSinConfirmar_DevuelveMensaje()
    {
        var model = ValidEdit();
        model.Password = "123Pa$$word!";

        Assert.Contains(Validate(model), r => r.ErrorMessage == "Debe confirmar la nueva contraseña.");
    }

    [Fact]
    public void Edit_ContrasenasDistintas_DevuelveMensaje()
    {
        var model = ValidEdit();
        model.Password = "123Pa$$word!";
        model.ConfirmPassword = "otra";

        Assert.Contains(Validate(model), r => r.ErrorMessage == "La contraseña y la confirmación de contraseña deben coincidir.");
    }

    [Fact]
    public void Edit_MontoAdicionalNegativo_DevuelveMensaje()
    {
        var model = ValidEdit();
        model.AdditionalAmount = -5m;

        Assert.Contains(Validate(model), r => r.ErrorMessage == "El monto adicional no puede ser negativo.");
    }
}
