using Microsoft.EntityFrameworkCore;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using Erp.Infra.Data.Context;
using Erp.Infra.Data.Helpers;

namespace Erp.Infra.Data.Repositories;

public sealed class SupplierRepository : ISupplierRepository
{
    private const string LikeEscape = "\\";

    private readonly ErpDbContext _context;

    public SupplierRepository(ErpDbContext context)
    {
        _context = context;
    }

    public void Add(Supplier supplier)
    {
        _context.Suppliers.Add(supplier);
    }

    public async Task<Supplier?> FirstOrDefaultAsync(int id, CancellationToken ct = default)
    {
        return await _context.Suppliers
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id, ct);
    }

    public async Task<Supplier?> FindForUpdateAsync(int id, CancellationToken ct = default)
    {
        return await _context.Suppliers
            .FirstOrDefaultAsync(s => s.Id == id, ct);
    }

    public async Task<bool> CnpjExistsAsync(string cnpj, int? ignoreSupplierId = null, CancellationToken ct = default)
    {
        return await _context.Suppliers
            .AnyAsync(s => s.Cnpj == cnpj && (ignoreSupplierId == null || s.Id != ignoreSupplierId), ct);
    }

    public async Task<PagedResult<Supplier>> ListAllAsync(int pageNumber, int pageSize, string? search = null, string? cnpjSearch = null, bool includeDisabled = false, CancellationToken ct = default)
    {
        var query = _context.Suppliers.AsNoTracking();

        if (!includeDisabled)
            query = query.Where(s => !s.IsDisabled);

        if (search is not null)
        {
            var name = ContainsPattern(search);

            if (cnpjSearch is null)
            {
                query = query.Where(s => EF.Functions.ILike(s.Name, name, LikeEscape));
            }
            else
            {
                var cnpj = ContainsPattern(cnpjSearch);
                query = query.Where(s => EF.Functions.ILike(s.Name, name, LikeEscape)
                    || EF.Functions.ILike(s.Cnpj, cnpj, LikeEscape));
            }
        }

        return await PaginationHelper.CreatePaginationResponseAsync(
            query.OrderBy(s => s.Name).ThenBy(s => s.Id), pageNumber, pageSize, ct);
    }

    // A barra é escapada primeiro para não duplicar os escapes de % e _.
    private static string ContainsPattern(string term) =>
        "%" + term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
}
