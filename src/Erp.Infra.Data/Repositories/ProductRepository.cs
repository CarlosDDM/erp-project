using Microsoft.EntityFrameworkCore;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using Erp.Infra.Data.Context;
using Erp.Infra.Data.Helpers;

namespace Erp.Infra.Data.Repositories;

public sealed class ProductRepository : IProductRepository
{
    private readonly ErpDbContext _context;

    public ProductRepository(ErpDbContext context)
    {
        _context = context;
    }

    public async Task<Product> AddAsync(Product product, CancellationToken ct = default)
    {
        _context.Products.Add(product);

        await _context.SaveChangesAsync(ct);

        return product;
    }

    public async Task<PagedResult<Product>> ListAllAsync(int pageNumber, int pageSize, CancellationToken ct = default)
    {

        var query = _context.Products
            .AsNoTracking()
            .Include(x => x.SellingPrices
                .Where(p => p.CompanyId == null)
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .Take(1))
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id);

        return await PaginationHelper.CreatePaginationResponseAsync(query, pageNumber, pageSize, ct);

    }

    public async Task<bool> ExistsBarcodeAsync(string barcode, CancellationToken ct = default)
    {
        return await _context.Products.AnyAsync(x => x.Barcode == barcode, ct);
    }

    public async Task<Product?> FirstOrDefaultAsync(int id, CancellationToken ct = default)
    {
      return await _context.Products
            .AsNoTracking()
            .Include(x => x.SellingPrices
                .Where(p => p.CompanyId == null)
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .Take(1))
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    }

    public async Task<Product?> FirstOrDefaultByBarcodeAsync(string barcode, CancellationToken ct = default)
    {
        return await _context.Products
            .AsNoTracking()
            .Include(x => x.SellingPrices
                .Where(p => p.CompanyId == null)
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .Take(1))
            .FirstOrDefaultAsync(x => x.Barcode == barcode, ct);
    }

    public async Task<Product> UpdateAsync(Product product, CancellationToken ct = default)
    {
        _context.Products.Update(product);
        await _context.SaveChangesAsync(ct);

        return product;
    }

    public async Task<bool> SoftDeleteAsync(Product product, CancellationToken ct = default)
    {
        _context.Products.Update(product);

        var changes = await _context.SaveChangesAsync(ct);
        return changes > 0;
    }

}

