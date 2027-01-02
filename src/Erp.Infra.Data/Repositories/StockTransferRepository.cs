using Microsoft.EntityFrameworkCore;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;
using Erp.Infra.Data.Context;
using Erp.Infra.Data.Helpers;

namespace Erp.Infra.Data.Repositories;

public sealed class StockTransferRepository : IStockTransferRepository
{
    private readonly ErpDbContext _context;

    public StockTransferRepository(ErpDbContext context)
    {
        _context = context;
    }

    public void Add(StockTransfer transfer)
    {
        _context.StockTransfers.Add(transfer);
    }

    public async Task<StockTransfer?> FindForUpdateAsync(int id, CancellationToken ct = default)
    {
        return await _context.StockTransfers
            .Include(t => t.Items)
            .FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public async Task<StockTransferDetail?> FindDetailAsync(int id, CancellationToken ct = default)
    {
        var transfer = await Summaries(_context.StockTransfers.AsNoTracking().Where(t => t.Id == id))
            .FirstOrDefaultAsync(ct);

        if (transfer is null)
            return null;

        // O histórico precisa mostrar também produtos excluídos.
        var items = await (
            from item in _context.Set<StockTransferItem>().AsNoTracking()
            join product in _context.Products.IgnoreQueryFilters() on item.ProductId equals product.Id
            where item.TransferId == id
            orderby product.Name, item.Id
            select new StockTransferItemDetail(item.Id, product.Id, product.Name, product.Barcode, item.Quantity))
            .ToListAsync(ct);

        return new StockTransferDetail(transfer, items);
    }

    public async Task<PagedResult<StockTransferSummary>> ListAllAsync(int pageNumber, int pageSize, int? companyId = null,
        StockTransferStatus? status = null, CancellationToken ct = default)
    {
        var transfers = _context.StockTransfers.AsNoTracking();

        if (companyId is not null)
            transfers = transfers.Where(t => t.FromCompanyId == companyId || t.ToCompanyId == companyId);

        if (status is not null)
            transfers = transfers.Where(t => t.Status == status);

        return await PaginationHelper.CreatePaginationResponseAsync(Summaries(transfers), pageNumber, pageSize, ct);
    }

    private IQueryable<StockTransferSummary> Summaries(IQueryable<StockTransfer> transfers) =>
        from transfer in transfers
        join origin in _context.Companies on transfer.FromCompanyId equals origin.Id
        join destination in _context.Companies on transfer.ToCompanyId equals destination.Id
        join user in _context.Users on transfer.UserId equals user.Id
        orderby transfer.CreatedAt descending, transfer.Id descending
        select new StockTransferSummary(transfer.Id, origin.Id, origin.Name, destination.Id, destination.Name,
            user.Id, user.Name, transfer.Status, transfer.CreatedAt, transfer.UpdatedAt);
}
