using ArtemisBankingPro.Core.Domain.Entities;

namespace ArtemisBankingPro.Core.Application.Interfaces.Repositories;

public interface ILoanRepository : IGenericRepository<Loan>
{
    Task<Loan?> GetByNumberAsync(string number);

    /// <summary>Préstamo con su tabla de amortización, ordenada por número de cuota.</summary>
    Task<Loan?> GetWithInstallmentsAsync(int id);

    Task<List<Loan>> GetByUserAsync(string userId);

    /// <summary>Indica si el cliente ya tiene un préstamo activo.</summary>
    Task<bool> HasActiveLoanAsync(string userId);

    /// <summary>Indica si el número ya existe como préstamo.</summary>
    Task<bool> NumberExistsAsync(string number);
}
