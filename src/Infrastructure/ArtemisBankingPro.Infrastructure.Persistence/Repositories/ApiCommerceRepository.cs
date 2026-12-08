using ArtemisBankingPro.Core.Application.Dtos.Commerces;
using ArtemisBankingPro.Core.Application.Dtos.Common;
using ArtemisBankingPro.Core.Application.Interfaces.Repositories;
using ArtemisBankingPro.Core.Domain.Entities;
using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.Infrastructure.Persistence.Repositories;

public class ApiCommerceRepository(ApplicationContext context) : IApiCommerceRepository
{
    private IQueryable<ApiCommerceDto> Projection() =>
        context.Commerces.AsNoTracking().Select(c => new ApiCommerceDto
        {
            Id = c.Id,
            Name = c.Name,
            Description = c.Description,
            Email = c.Email,
            PhoneNumber = c.PhoneNumber,
            Rnc = c.Rnc,
            IsActive = c.IsActive,
            UserId = c.UserId,
            CreatedAt = c.CreatedAt
        });

    public async Task<PagedResultDto<ApiCommerceDto>> GetPagedAsync(bool? isActive, int page, int pageSize)
    {
        var query = Projection();
        if (isActive is not null)
            query = query.Where(c => c.IsActive == isActive);

        var total = await query.CountAsync();
        var data = await query
            .OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResultDto<ApiCommerceDto> { Page = page, PageSize = pageSize, TotalRecords = total, Data = data };
    }

    public Task<ApiCommerceDto?> GetByIdAsync(int id) =>
        Projection().FirstOrDefaultAsync(c => c.Id == id);

    public async Task<ApiCommerceConflict> FindConflictAsync(string rnc, string email, int? excludeId)
    {
        var others = context.Commerces.AsNoTracking().Where(c => excludeId == null || c.Id != excludeId);
        if (await others.AnyAsync(c => c.Rnc == rnc)) return ApiCommerceConflict.Rnc;
        if (await others.AnyAsync(c => c.Email == email)) return ApiCommerceConflict.Email;
        return ApiCommerceConflict.None;
    }

    public async Task<ApiCommerceDto> CreateAsync(ApiCommerceDataDto data, string adminId)
    {
        var commerce = new Commerce
        {
            Name = data.Name,
            Description = data.Description,
            Email = data.Email,
            PhoneNumber = data.PhoneNumber,
            Rnc = data.Rnc,
            IsActive = true,
            CreatedByUserId = adminId
        };

        context.Commerces.Add(commerce);
        await context.SaveChangesAsync();
        return (await GetByIdAsync(commerce.Id))!;
    }

    public async Task UpdateAsync(int id, ApiCommerceDataDto data)
    {
        var commerce = await context.Commerces.FirstAsync(c => c.Id == id);
        commerce.Name = data.Name;
        commerce.Description = data.Description;
        commerce.Email = data.Email;
        commerce.PhoneNumber = data.PhoneNumber;
        commerce.Rnc = data.Rnc;
        await context.SaveChangesAsync(); // IsActive no se toca aquí
    }

    public async Task<string?> SetActiveAsync(int id, bool isActive)
    {
        var commerce = await context.Commerces.FirstAsync(c => c.Id == id);
        commerce.IsActive = isActive;
        await context.SaveChangesAsync();
        return commerce.UserId;
    }
}
