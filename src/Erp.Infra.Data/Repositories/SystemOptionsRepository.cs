using Microsoft.EntityFrameworkCore;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using Erp.Infra.Data.Context;

namespace Erp.Infra.Data.Repositories;

public sealed class SystemOptionsRepository : ISystemOptionsRepository
{
    private readonly ErpDbContext _context;

    public SystemOptionsRepository(ErpDbContext context)
    {
        _context = context;
    }

    public async Task<(SystemOptions? General, SystemOptions? Store)> FindAsync(int? companyId,
        CancellationToken ct = default)
    {
        var rows = await _context.SystemOptions
            .Where(o => o.IsGeneral || (companyId != null && o.CompanyId == companyId))
            .ToListAsync(ct);

        return (rows.FirstOrDefault(o => o.IsGeneral), rows.FirstOrDefault(o => !o.IsGeneral));
    }

    public void Add(SystemOptions options)
    {
        _context.SystemOptions.Add(options);
    }
}
