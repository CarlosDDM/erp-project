using Microsoft.EntityFrameworkCore;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using Erp.Infra.Data.Context;
using Erp.Infra.Data.Helpers;

namespace Erp.Infra.Data.Repositories;

public sealed class SupplierPurchasingRepository : ISupplierPurchasingRepository
{
    private readonly ErpDbContext _context;

    public SupplierPurchasingRepository(ErpDbContext context)
    {
        _context = context;
    }

    public void Add(SupplierPurchasing purchasing)
    {
        _context.SuppliersPurchasing.Add(purchasing);
    }

    public async Task<PurchaseDetail?> FindDetailAsync(int id, CancellationToken ct = default)
    {
        return await Details(_context.SuppliersPurchasing.AsNoTracking().Where(p => p.Id == id))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<List<PurchaseDetail>> ListDetailsByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
    {
        var found = await Details(_context.SuppliersPurchasing.AsNoTracking().Where(p => ids.Contains(p.Id)))
            .ToListAsync(ct);

        return found.OrderBy(p => p.Id).ToList();
    }

    public async Task<PagedResult<PurchaseDetail>> ListAllAsync(int pageNumber, int pageSize, int? companyId = null, int? supplierId = null,
        int? productId = null, DateTime? from = null, DateTime? to = null, CancellationToken ct = default)
    {
        var purchases = _context.SuppliersPurchasing.AsNoTracking();

        if (companyId is not null)
            purchases = purchases.Where(p => p.CompanyId == companyId);

        if (supplierId is not null)
            purchases = purchases.Where(p => p.SupplierId == supplierId);

        if (productId is not null)
            purchases = purchases.Where(p => p.ProductId == productId);

        if (from is not null)
            purchases = purchases.Where(p => p.CreatedAt >= from);

        if (to is not null)
            purchases = purchases.Where(p => p.CreatedAt <= to);

        return await PaginationHelper.CreatePaginationResponseAsync(Details(purchases), pageNumber, pageSize, ct);
    }

    // O histórico precisa mostrar também produtos excluídos.
    private IQueryable<PurchaseDetail> Details(IQueryable<SupplierPurchasing> purchases) =>
        from purchase in purchases
        join company in _context.Companies on purchase.CompanyId equals company.Id
        join supplier in _context.Suppliers on purchase.SupplierId equals supplier.Id
        join product in _context.Products.IgnoreQueryFilters() on purchase.ProductId equals product.Id
        join user in _context.Users on purchase.UserId equals user.Id
        orderby purchase.CreatedAt descending, purchase.Id descending
        select new PurchaseDetail(purchase.Id, company.Id, company.Name, supplier.Id, supplier.Name, product.Id, product.Name,
            user.Id, user.Name, purchase.Quantity, purchase.UnitPrice, purchase.CreatedAt,
            purchase.Discount, purchase.Freight, purchase.AddedTaxes, purchase.RecoverableTaxes);
}
