namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

/// <summary>
/// Genera números de 9 dígitos que no existen ni como cuenta de ahorro ni como préstamo.
/// Usar también al crear cuentas secundarias (#15) y préstamos (#13).
/// </summary>
public interface IProductNumberGenerator
{
    Task<string> GenerateAsync();
}
