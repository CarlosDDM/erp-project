using Microsoft.EntityFrameworkCore;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;
using Erp.Infra.Data.Context;
using Erp.Infra.Data.Helpers;

namespace Erp.Infra.Data.Repositories;

public sealed class DevolutionRepository : IDevolutionRepository
{
    private readonly ErpDbContext _context;

    public DevolutionRepository(ErpDbContext context)
    {
        _context = context;
    }

    public async Task<Devolution?> FindForUpdateAsync(int id, CancellationToken ct = default)
    {
        return await _context.Devolutions
            .Include(d => d.DevolutionItems)
            .FirstOrDefaultAsync(d => d.Id == id, ct);
    }

    public async Task<Dictionary<int, int>> FindProductIdsAsync(IReadOnlyCollection<int> orderItemIds,
        CancellationToken ct = default)
    {
        return await _context.Set<OrderItem>()
            .AsNoTracking()
            .Where(i => orderItemIds.Contains(i.Id))
            .ToDictionaryAsync(i => i.Id, i => i.ProductId, ct);
    }

    public async Task<DevolutionDetail?> FindDetailAsync(int id, CancellationToken ct = default)
    {
        var devolution = await Summaries(_context.Devolutions.AsNoTracking().Where(d => d.Id == id))
            .FirstOrDefaultAsync(ct);

        if (devolution is null)
            return null;

        // O histórico precisa mostrar também produtos excluídos.
        var items = await (
            from item in _context.Set<DevolutionItem>().AsNoTracking()
            join line in _context.Set<OrderItem>().AsNoTracking() on item.OrderItemId equals line.Id
            join product in _context.Products.IgnoreQueryFilters() on line.ProductId equals product.Id
            where item.DevolutionId == id
            orderby item.Id
            select new DevolutionItemDetail(item.Id, line.Id, product.Id, product.Name, product.Barcode, item.Quantity,
                item.ReturnToStock, item.RefundAmount, item.Status, item.CreatedAt, line.PackagingName, line.PackageUnits))
            .ToListAsync(ct);

        return new DevolutionDetail(devolution, items);
    }

    public async Task<PagedResult<DevolutionSummary>> ListAllAsync(int pageNumber, int pageSize, int? orderId = null,
        int? companyId = null, DateTime? from = null, DateTime? to = null, bool onlyPending = false,
        CancellationToken ct = default)
    {
        var devolutions = _context.Devolutions.AsNoTracking();

        if (orderId is not null)
            devolutions = devolutions.Where(d => d.OrderId == orderId);

        if (companyId is not null)
            devolutions = devolutions.Where(d => d.CompanyId == companyId);

        if (from is not null)
            devolutions = devolutions.Where(d => d.CreatedAt >= from);

        if (to is not null)
            devolutions = devolutions.Where(d => d.CreatedAt <= to);

        if (onlyPending)
            devolutions = devolutions.Where(d => d.DevolutionItems.Any(i => i.Status == DevolutionItemStatus.Pending));

        return await PaginationHelper.CreatePaginationResponseAsync(Summaries(devolutions), pageNumber, pageSize, ct);
    }

    private IQueryable<DevolutionSummary> Summaries(IQueryable<Devolution> devolutions) =>
        from devolution in devolutions
        join company in _context.Companies on devolution.CompanyId equals company.Id
        join user in _context.Users on devolution.UserId equals user.Id
        orderby devolution.CreatedAt descending, devolution.Id descending
        select new DevolutionSummary(devolution.Id, devolution.OrderId, company.Id, company.Name, user.Id, user.Name,
            devolution.Reason,
            _context.Set<DevolutionItem>()
                .Where(i => i.DevolutionId == devolution.Id && i.Status == DevolutionItemStatus.Approved)
                .Sum(i => i.RefundAmount),
            devolution.CreatedAt, devolution.UpdatedAt,
            _context.Set<DevolutionItem>()
                .Any(i => i.DevolutionId == devolution.Id && i.Status == DevolutionItemStatus.Pending))
        {
            ChannelName = _context.Orders
                .Where(o => o.Id == devolution.OrderId)
                .SelectMany(o => _context.SalesChannels.Where(c => c.Id == o.ChannelId).Select(c => c.Name))
                .FirstOrDefault()
        };

    public Task<bool> IsChannelSaleAsync(int orderId, CancellationToken ct = default)
        => _context.Orders.AnyAsync(o => o.Id == orderId && o.ChannelId != null, ct);
}
