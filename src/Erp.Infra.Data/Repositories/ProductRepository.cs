using Microsoft.EntityFrameworkCore;
using Npgsql;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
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

        await SaveAsync(ct);

        return product;
    }

    public async Task<PagedResult<Product>> ListAllAsync(int pageNumber, int pageSize, CancellationToken ct = default)
    {
        return await ListPageAsync(ProductsWithNetworkPrice(), pageNumber, pageSize, ct);
    }

    public async Task<PagedResult<Product>> ListAllAsync(int pageNumber, int pageSize, Company company, CancellationToken ct = default)
    {
        return await ListPageAsync(ProductsWithCompanyPrice(company), pageNumber, pageSize, ct);
    }

    public async Task<PagedResult<Product>> SearchAsync(int pageNumber, int pageSize, Company? company, string? search,
        IReadOnlyCollection<int>? categoryIds, ProductBlockType? blocked = null, bool withoutPrice = false,
        CancellationToken ct = default)
    {
        var products = company is null ? ProductsWithNetworkPrice() : ProductsWithCompanyPrice(company);

        if (categoryIds is not null)
            products = products.Where(x => x.CategoryId != null && categoryIds.Contains(x.CategoryId.Value));

        if (blocked is not null)
            products = products.Where(x => x.Blocks.Any(b => b.Type == blocked));

        if (withoutPrice)
        {
            // O mesmo alcance do preço vigente: o da rede, o da loja e o da matriz dela.
            int? companyId = company?.Id, parentId = company?.ParentCompanyId;
            products = products.Where(x => !_context.SellingPrices.Any(p => p.ProductId == x.Id
                && (p.CompanyId == null || p.CompanyId == companyId || (parentId != null && p.CompanyId == parentId))));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();

            products = products.Where(x => x.Name.ToLower().Contains(term)
                || (x.Brand != null && x.Brand.ToLower().Contains(term))
                || x.Barcode == term
                || x.Packagings.Any(k => k.IsActive && k.Barcode == term));
        }

        return await ListPageAsync(products, pageNumber, pageSize, ct);
    }

    public async Task<List<Product>> ListByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
    {
        return await _context.Products
            .AsNoTracking()
            .Where(x => ids.Contains(x.Id))
            .ToListAsync(ct);
    }

    public async Task<List<Product>> ListByIdsIncludingDeletedAsync(IReadOnlyCollection<int> ids,
        CancellationToken ct = default)
    {
        return await _context.Products
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => ids.Contains(x.Id))
            .ToListAsync(ct);
    }

    public async Task<List<Product>> ListForSaleAsync(IReadOnlyCollection<int> ids, IReadOnlyCollection<string> barcodes,
        Company company, CancellationToken ct = default)
    {
        return await ProductsWithCompanyPrice(company)
            .Where(x => ids.Contains(x.Id) || (x.Barcode != null && barcodes.Contains(x.Barcode))
                || x.Packagings.Any(k => k.IsActive && k.Barcode != null && barcodes.Contains(k.Barcode)))
            .ToListAsync(ct);
    }

    public async Task<bool> ExistsBarcodeAsync(string barcode, CancellationToken ct = default)
    {
        return await _context.Products.AnyAsync(
            x => x.Barcode == barcode || x.Packagings.Any(k => k.IsActive && k.Barcode == barcode), ct);
    }

    public async Task<Product?> FirstOrDefaultAsync(int id, CancellationToken ct = default)
    {
        return await ProductsWithNetworkPrice()
            .FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<Product?> FirstOrDefaultAsync(int id, Company company, CancellationToken ct = default)
    {
        return await ProductsWithCompanyPrice(company)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<Product?> FindForUpdateAsync(int id, CancellationToken ct = default)
    {
        return await _context.Products.FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<Product?> FirstOrDefaultByBarcodeAsync(string barcode, CancellationToken ct = default)
    {
        return await ProductsWithNetworkPrice()
            .FirstOrDefaultAsync(x => x.Barcode == barcode || x.Packagings.Any(k => k.IsActive && k.Barcode == barcode), ct);
    }

    public async Task<Product?> FirstOrDefaultByBarcodeAsync(string barcode, Company company, CancellationToken ct = default)
    {
        return await ProductsWithCompanyPrice(company)
            .FirstOrDefaultAsync(x => x.Barcode == barcode || x.Packagings.Any(k => k.IsActive && k.Barcode == barcode), ct);
    }

    private IQueryable<Product> ProductsWithNetworkPrice()
    {
        return _context.Products
            .AsNoTracking()
            .Include(x => x.Blocks)
            .Include(x => x.Packagings)
                .ThenInclude(k => k.Prices
                    .Where(p => p.CompanyId == null)
                    .OrderByDescending(p => p.CreatedAt)
                    .ThenByDescending(p => p.Id)
                    .Take(1))
            .Include(x => x.SellingPrices
                .Where(p => p.CompanyId == null)
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .Take(1));
    }

    private IQueryable<Product> ProductsWithCompanyPrice(Company company)
    {
        var companyId = company.Id;
        var parentCompanyId = company.ParentCompanyId;

        return _context.Products
            .AsNoTracking()
            .Include(x => x.Blocks)
            .Include(x => x.Packagings)
                .ThenInclude(k => k.Prices
                    .Where(p => p.CompanyId == null
                        || p.CompanyId == companyId
                        || (parentCompanyId != null && p.CompanyId == parentCompanyId))
                    .OrderByDescending(p => p.CreatedAt)
                    .ThenByDescending(p => p.Id)
                    .Take(1))
            .Include(x => x.SellingPrices
                .Where(p => p.CompanyId == null
                    || p.CompanyId == companyId
                    || (parentCompanyId != null && p.CompanyId == parentCompanyId))
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .Take(1));
    }

    private static Task<PagedResult<Product>> ListPageAsync(IQueryable<Product> products, int pageNumber, int pageSize, CancellationToken ct)
    {
        var query = products
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id);

        return PaginationHelper.CreatePaginationResponseAsync(query, pageNumber, pageSize, ct);
    }

    public async Task<Product> UpdateAsync(Product product, CancellationToken ct = default)
    {
        // Só o produto: preços e bloqueios vieram juntos para a resposta e não podem ser regravados.
        _context.Entry(product).State = EntityState.Modified;
        await SaveAsync(ct);

        return product;
    }

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new DuplicateRecordException(ex);
        }
    }

    public async Task<bool> SoftDeleteAsync(Product product, CancellationToken ct = default)
    {
        _context.Entry(product).State = EntityState.Modified;

        var changes = await _context.SaveChangesAsync(ct);
        return changes > 0;
    }

}

