using Microsoft.EntityFrameworkCore;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using Erp.Infra.Data.Context;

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

    public Task<PagedResult<Company>> ListAllAsync(int pageNumber, int pageSize, CancellationToken ct = default)
    {
        throw new NotImplementedException();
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
