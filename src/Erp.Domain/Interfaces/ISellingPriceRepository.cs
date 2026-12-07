using Erp.Domain.Entities;

namespace Erp.Domain.Interfaces;

public interface ISellingPriceRepository
{
    Task<SellingPrice> AddAsync(SellingPrice sellingPrice, CancellationToken ct = default);
}
