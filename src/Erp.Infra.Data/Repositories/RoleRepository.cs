using Microsoft.EntityFrameworkCore;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using Erp.Infra.Data.Context;

namespace Erp.Infra.Data.Repositories;

public sealed class RoleRepository : IRoleRepository
{
    private readonly ErpDbContext _context;

    public RoleRepository(ErpDbContext context)
    {
        _context = context;
    }

    public void Add(Role role)
    {
        _context.Roles.Add(role);
    }

    public async Task<Role?> FirstOrDefaultAsync(int id, CancellationToken ct = default)
    {
        return await _context.Roles
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, ct);
    }

    public async Task<Role?> FindForUpdateAsync(int id, CancellationToken ct = default)
    {
        return await _context.Roles
            .FirstOrDefaultAsync(r => r.Id == id, ct);
    }

    public async Task<bool> TypeExistsAsync(string type, int? ignoreRoleId = null, CancellationToken ct = default)
    {
        var lowered = type.ToLowerInvariant();

        return await _context.Roles
            .AnyAsync(r => r.Type.ToLower() == lowered && (ignoreRoleId == null || r.Id != ignoreRoleId), ct);
    }

    public async Task<List<Role>> ListAllAsync(CancellationToken ct = default)
    {
        return await _context.Roles
            .AsNoTracking()
            .OrderBy(r => r.Type)
            .ThenBy(r => r.Id)
            .ToListAsync(ct);
    }
}
