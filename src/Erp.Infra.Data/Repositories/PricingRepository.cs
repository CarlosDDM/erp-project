using Microsoft.EntityFrameworkCore;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;
using Erp.Infra.Data.Context;

namespace Erp.Infra.Data.Repositories;

public sealed class PricingRepository : IPricingRepository
{
    private readonly ErpDbContext _context;

    public PricingRepository(ErpDbContext context)
    {
        _context = context;
    }

    public async Task<List<ProductPricing>> ListAsync(Company company, int? productId = null, string? search = null,
        IReadOnlyCollection<int>? categoryIds = null, CancellationToken ct = default)
    {
        var companyId = company.Id;
        var parentCompanyId = company.ParentCompanyId;
        var products = _context.Products.AsNoTracking();

        if (productId is not null)
            products = products.Where(p => p.Id == productId);

        if (categoryIds is not null)
            products = products.Where(p => p.CategoryId != null && categoryIds.Contains(p.CategoryId.Value));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            products = products.Where(p => p.Name.ToLower().Contains(term) || p.Barcode == term
                || p.Packagings.Any(k => k.IsActive && k.Barcode == term));
        }

        var query =
            from product in products
            from stock in _context.Stocks
                .Where(s => s.ProductId == product.Id && s.CompanyId == companyId)
                .DefaultIfEmpty()
            orderby product.Name, product.Id
            select new ProductPricing(product.Id, product.Name, product.Barcode, product.CategoryId, product.MarkupPercent,
                stock!.RealCost, stock.NetCost,
                _context.SellingPrices
                    .Where(p => p.ProductId == product.Id
                        && (p.CompanyId == null
                            || p.CompanyId == companyId
                            || (parentCompanyId != null && p.CompanyId == parentCompanyId)))
                    .OrderByDescending(p => p.CreatedAt)
                    .ThenByDescending(p => p.Id)
                    .Select(p => (decimal?)p.Price)
                    .FirstOrDefault());

        return await query.ToListAsync(ct);
    }
}
