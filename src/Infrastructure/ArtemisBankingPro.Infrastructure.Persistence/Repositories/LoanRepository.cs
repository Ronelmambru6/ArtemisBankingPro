using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Core.Domain.Enums;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class LoanRepository(ApplicationContext context) : GenericRepository<Loan>(context), ILoanRepository
{
    public Task<Loan?> GetByNumberAsync(string number) =>
        Set.FirstOrDefaultAsync(l => l.Number == number);

    public Task<Loan?> GetWithInstallmentsAsync(int id) =>
        Set.Include(l => l.Installments.OrderBy(i => i.Number))
            .FirstOrDefaultAsync(l => l.Id == id);

    public Task<List<Loan>> GetByUserAsync(string userId) =>
        Set.AsNoTracking().Where(l => l.UserId == userId).OrderByDescending(l => l.CreatedAt).ToListAsync();

    public Task<bool> HasActiveLoanAsync(string userId) =>
        Set.AnyAsync(l => l.UserId == userId && l.Status == LoanStatus.Active);

    public Task<bool> NumberExistsAsync(string number) => Set.AnyAsync(l => l.Number == number);
}
