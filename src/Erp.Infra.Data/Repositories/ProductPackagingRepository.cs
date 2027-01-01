using Microsoft.EntityFrameworkCore;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using Erp.Infra.Data.Context;

namespace Erp.Infra.Data.Repositories;

public sealed class ProductPackagingRepository : IProductPackagingRepository
{
    private readonly ErpDbContext _context;

    public ProductPackagingRepository(ErpDbContext context)
    {
        _context = context;
    }

    public Task<ProductPackaging?> FindForUpdateAsync(int productId, int id, CancellationToken ct = default)
        => _context.ProductPackagings.FirstOrDefaultAsync(p => p.Id == id && p.ProductId == productId, ct);

    public void Add(ProductPackaging packaging) => _context.ProductPackagings.Add(packaging);

    public void Add(PackagingPrice price) => _context.Set<PackagingPrice>().Add(price);

    public void Remove(ProductPackaging packaging) => _context.ProductPackagings.Remove(packaging);

    public Task<bool> IsUsedAsync(int id, CancellationToken ct = default)
        => _context.Set<OrderItem>().AnyAsync(i => i.PackagingId == id, ct);
}
