using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using Erp.Infra.Data.Context;

namespace Erp.Infra.Data.Repositories;

public sealed class SellingPriceRepository : ISellingPriceRepository
{
    private readonly ErpDbContext _context;

    public SellingPriceRepository(ErpDbContext context)
    {
        _context = context;
    }

    public async Task<SellingPrice> AddAsync(SellingPrice sellingPrice, CancellationToken ct = default)
    {
        _context.SellingPrices.Add(sellingPrice);

        await _context.SaveChangesAsync(ct);

        return sellingPrice;
    }
}
