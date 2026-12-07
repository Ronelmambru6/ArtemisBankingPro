namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

public interface IPrincipalAccountRepository
{
    /// <summary>Crea la cuenta principal activa con número único y, si el monto es mayor que 0, su transacción de CRÉDITO.</summary>
    Task<string> CreatePrincipalAccountAsync(string userId, decimal initialBalance, string adminId);

    /// <summary>Suma el monto a la cuenta principal y registra un CRÉDITO administrativo. False si no tiene cuenta principal activa.</summary>
    Task<bool> AddToPrincipalAccountAsync(string userId, decimal amount, string adminId);
}
