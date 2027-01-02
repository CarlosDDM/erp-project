using Microsoft.EntityFrameworkCore;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;
using Erp.Infra.Data.Context;
using Erp.Infra.Data.Helpers;

namespace Erp.Infra.Data.Repositories;

public sealed class GoodsReceiptRepository : IGoodsReceiptRepository
{
    private readonly ErpDbContext _context;

    public GoodsReceiptRepository(ErpDbContext context)
    {
        _context = context;
    }

    public void Add(GoodsReceipt receipt) => _context.GoodsReceipts.Add(receipt);

    public void Add(GoodsReceiptRead read) => _context.GoodsReceiptReads.Add(read);

    public Task<GoodsReceipt?> FindForUpdateAsync(int id, CancellationToken ct = default)
        => _context.GoodsReceipts
            .Include(r => r.Items)
            .Include(r => r.Decisions)
            .Include(r => r.Events)
            .Include(r => r.Entries)
            .AsSplitQuery()
            .FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<int?> FindIdByClientIdAsync(Guid clientId, CancellationToken ct = default)
        => await _context.GoodsReceipts.Where(r => r.ClientId == clientId).Select(r => (int?)r.Id)
            .FirstOrDefaultAsync(ct);

    public uint VersionOf(GoodsReceipt receipt) => _context.Entry(receipt).Property<uint>("Version").CurrentValue;

    public Task<bool> NumberExistsAsync(int supplierId, string number, string series, int? ignoreId,
        CancellationToken ct = default)
        => _context.GoodsReceipts.AnyAsync(r => r.SupplierId == supplierId && r.Number == number && r.Series == series
            && r.Id != ignoreId
            && r.Status != GoodsReceiptStatus.Canceled && r.Status != GoodsReceiptStatus.Reversed, ct);

    public Task<PagedResult<ReceiptSummary>> ListAsync(int pageNumber, int pageSize, int? companyId, int? supplierId,
        GoodsReceiptStatus? status, CancellationToken ct = default)
    {
        var receipts = _context.GoodsReceipts.AsNoTracking();

        if (companyId is not null)
            receipts = receipts.Where(r => r.CompanyId == companyId);

        if (supplierId is not null)
            receipts = receipts.Where(r => r.SupplierId == supplierId);

        if (status is not null)
            receipts = receipts.Where(r => r.Status == status);

        var query =
            from receipt in receipts
            join company in _context.Companies on receipt.CompanyId equals company.Id
            join supplier in _context.Suppliers on receipt.SupplierId equals supplier.Id
            orderby receipt.CreatedAt descending, receipt.Id descending
            select new ReceiptSummary(receipt.Id, company.Id, company.Name, supplier.Id, supplier.Name, receipt.Number,
                receipt.Series, receipt.ArrivedOn, receipt.CreatedAt, receipt.Status, receipt.Items.Count,
                receipt.Items.Sum(i => Math.Round(i.Quantity * i.UnitPrice, 2))
                    - receipt.Discount + receipt.Freight + receipt.AddedTaxes);

        return PaginationHelper.CreatePaginationResponseAsync(query, pageNumber, pageSize, ct);
    }

    public Task<List<CountingSummary>> ListAwaitingCountAsync(int companyId, CancellationToken ct = default)
        => (from receipt in _context.GoodsReceipts.AsNoTracking()
            join supplier in _context.Suppliers on receipt.SupplierId equals supplier.Id
            where receipt.CompanyId == companyId && receipt.Status == GoodsReceiptStatus.AwaitingCount
            orderby receipt.SentAt descending, receipt.Id descending
            select new CountingSummary(receipt.Id, supplier.Name, receipt.Number, receipt.ArrivedOn, receipt.SentAt,
                receipt.Round,
                (from read in _context.GoodsReceiptReads
                 join user in _context.Users on read.UserId equals user.Id
                 where read.ReceiptId == receipt.Id && read.Round == receipt.Round
                 orderby read.CreatedAt
                 select user.Name).FirstOrDefault()))
            .ToListAsync(ct);

    public Task<List<GoodsReceiptRead>> ListReadsAsync(int receiptId, CancellationToken ct = default)
        => _context.GoodsReceiptReads.AsNoTracking()
            .Where(r => r.ReceiptId == receiptId)
            .OrderBy(r => r.CreatedAt)
            .ToListAsync(ct);

    public Task<GoodsReceiptRead?> FindReadAsync(Guid id, CancellationToken ct = default)
        => _context.GoodsReceiptReads.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<List<int>> ProductsWithEntryAfterAsync(int companyId, IReadOnlyCollection<int> productIds,
        DateTime after, CancellationToken ct = default)
        => _context.StockMovements
            .Where(m => m.CompanyId == companyId && productIds.Contains(m.ProductId) && m.CreatedAt > after
                && m.Quantity > 0
                && (m.Type == StockMovementType.Purchase || m.Type == StockMovementType.Adjustment
                    || m.Type == StockMovementType.TransferIn))
            .Select(m => m.ProductId)
            .Distinct()
            .ToListAsync(ct);

    public async Task<T> WithLockAsync<T>(int receiptId, Func<Task<T>> action, CancellationToken ct = default)
        where T : Result
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);

        await _context.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM "GoodsReceipts" WHERE "Id" = {receiptId} FOR UPDATE""", ct);

        var result = await action();

        if (result.IsSuccess)
            await transaction.CommitAsync(ct);

        return result;
    }
}
