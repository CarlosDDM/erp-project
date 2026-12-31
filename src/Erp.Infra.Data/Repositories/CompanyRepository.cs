using Microsoft.EntityFrameworkCore;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Infra.Data.Context;
using Erp.Infra.Data.Helpers;

namespace Erp.Infra.Data.Repositories;

public sealed class CompanyRepository : ICompanyRepository
{
    private readonly ErpDbContext _context;
    public CompanyRepository(ErpDbContext context)
    {
        _context = context;
    }

    public async Task<Company> AddAsync(Company company, CancellationToken ct = default)
    {
        _context.Companies.Add(company);

        await _context.SaveChangesAsync(ct);

        return company;
    }

    public async Task<Company?> FirstOrDefaultAsync(int id, CancellationToken ct = default)
    {
        return await _context.Companies
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<PagedResult<Company>> ListAllAsync(int pageNumber, int pageSize, CompanyType? type = null, int? parentCompanyId = null, bool includeDisabled = false, CancellationToken ct = default)
    {
        var query = _context.Companies.AsNoTracking();

        if (type is not null)
            query = query.Where(c => c.Type == type);

        if (parentCompanyId is not null)
            query = query.Where(c => c.ParentCompanyId == parentCompanyId);

        if (!includeDisabled)
            query = query.Where(c => !c.IsDisabled);

        return await PaginationHelper.CreatePaginationResponseAsync(
            query.OrderBy(c => c.Name).ThenBy(c => c.Id), pageNumber, pageSize, ct);
    }

    public void Add(Company company)
    {
        _context.Companies.Add(company);
    }

    public async Task<Company?> FindForUpdateAsync(int id, CancellationToken ct = default)
    {
        return await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<bool> CnpjExistsAsync(string cnpj, int? ignoreCompanyId = null, CancellationToken ct = default)
    {
        return await _context.Companies
            .AnyAsync(c => c.Cnpj == cnpj && (ignoreCompanyId == null || c.Id != ignoreCompanyId), ct);
    }

    public async Task<bool> HasBranchesAsync(int companyId, CancellationToken ct = default)
    {
        return await _context.Companies
            .AnyAsync(c => c.ParentCompanyId == companyId, ct);
    }

    public async Task<bool> HasActiveBranchesAsync(int companyId, CancellationToken ct = default)
    {
        return await _context.Companies
            .AnyAsync(c => c.ParentCompanyId == companyId && !c.IsDisabled, ct);
    }

    public async Task<bool> SoftDeleteAsync(Company company, CancellationToken ct = default)
    {
        _context.Companies.Update(company);

        var changes = await _context.SaveChangesAsync(ct);
        return changes > 0;
    }

    public async Task<Company> UpdateAsync(Company company, CancellationToken ct = default)
    { 
        _context.Companies.Update(company);

        await _context.SaveChangesAsync(ct);

        return company;
    }
}
