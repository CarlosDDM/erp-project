using Microsoft.EntityFrameworkCore;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;
using Erp.Infra.Data.Context;

namespace Erp.Infra.Data.Repositories;

public sealed class ProductBlockRepository : IProductBlockRepository
{
    private readonly ErpDbContext _context;

    public ProductBlockRepository(ErpDbContext context)
    {
        _context = context;
    }

    public async Task<List<ProductBlock>> FindForUpdateAsync(int productId, ProductBlockType type, CancellationToken ct = default)
    {
        return await _context.ProductBlocks
            .Where(b => b.ProductId == productId && b.Type == type)
            .ToListAsync(ct);
    }

    public async Task<List<BlockedProduct>> FindBlockedAsync(ProductBlockType type, int companyId,
        IReadOnlyCollection<int> productIds, CancellationToken ct = default)
    {
        var blocked = await _context.ProductBlocks
            .AsNoTracking()
            .Where(b => b.Type == type
                && (b.CompanyId == null || b.CompanyId == companyId)
                && productIds.Contains(b.ProductId))
            .Join(_context.Products, b => b.ProductId, p => p.Id,
                (b, p) => new { b.ProductId, p.Name, b.Reason, b.CompanyId })
            .ToListAsync(ct);

        // Com o bloqueio da loja e o de todas, vale o motivo do da loja.
        return blocked
            .GroupBy(b => b.ProductId)
            .Select(g => g.OrderBy(b => b.CompanyId is null).First())
            .OrderBy(b => b.Name)
            .Select(b => new BlockedProduct(b.ProductId, b.Name, b.Reason))
            .ToList();
    }

    public void Add(ProductBlock block) => _context.ProductBlocks.Add(block);

    public void Remove(ProductBlock block) => _context.ProductBlocks.Remove(block);
}
