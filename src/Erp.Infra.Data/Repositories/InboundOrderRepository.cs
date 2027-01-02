using Microsoft.EntityFrameworkCore;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Inputs;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;
using Erp.Infra.Data.Context;
using Erp.Infra.Data.Helpers;

namespace Erp.Infra.Data.Repositories;

public sealed class InboundOrderRepository : IInboundOrderRepository
{
    private const string LikeEscape = "\\";

    private readonly ErpDbContext _context;

    public InboundOrderRepository(ErpDbContext context)
    {
        _context = context;
    }

    public void Add(InboundOrder order) => _context.InboundOrders.Add(order);

    public Task<InboundOrder?> FindForUpdateAsync(int id, CancellationToken ct = default)
        => Tracked().FirstOrDefaultAsync(o => o.Id == id, ct);

    public Task<InboundOrder?> FindByNumberForUpdateAsync(int channelId, string externalNumber, CancellationToken ct = default)
        => Tracked().FirstOrDefaultAsync(o => o.ChannelId == channelId && o.ExternalNumber == externalNumber, ct);

    // Consultas separadas evitam multiplicar itens x problemas. As tentativas antigas não precisam ser carregadas.
    private IQueryable<InboundOrder> Tracked() => _context.InboundOrders
        .Include(o => o.Items)
        .Include(o => o.Issues)
        .AsSplitQuery();

    public Task<List<int>> ListDueAsync(DateTime now, int take, CancellationToken ct = default)
        => _context.InboundOrders.AsNoTracking()
            .Where(o => o.Status == InboundOrderStatus.Received && (o.NextAttemptAt == null || o.NextAttemptAt <= now))
            .OrderBy(o => o.Id)
            .Select(o => o.Id)
            .Take(take)
            .ToListAsync(ct);

    public Task<int?> FindSaleIdAsync(int inboundOrderId, CancellationToken ct = default)
        => _context.Orders.AsNoTracking()
            .Where(o => o.InboundOrderId == inboundOrderId)
            .Select(o => (int?)o.Id)
            .FirstOrDefaultAsync(ct);

    public Task<int?> FindIdByNumberAsync(int channelId, string externalNumber, CancellationToken ct = default)
        => _context.InboundOrders.AsNoTracking()
            .Where(o => o.ChannelId == channelId && o.ExternalNumber == externalNumber)
            .Select(o => (int?)o.Id)
            .FirstOrDefaultAsync(ct);

    public Task<string?> FindPayloadAsync(int id, CancellationToken ct = default)
        => _context.InboundOrders.AsNoTracking()
            .Where(o => o.Id == id)
            .Select(o => o.Payload)
            .FirstOrDefaultAsync(ct);

    public async Task<PagedResult<InboundSummary>> ListAsync(int pageNumber, int pageSize, InboundFilter filter,
        CancellationToken ct = default)
    {
        var orders = _context.InboundOrders.AsNoTracking();

        if (filter.ChannelId is not null)
            orders = orders.Where(o => o.ChannelId == filter.ChannelId);

        if (filter.CompanyId is not null)
            orders = orders.Where(o => _context.SalesChannels
                .Any(c => c.Id == o.ChannelId && c.CompanyId == filter.CompanyId));

        if (filter.Status is not null)
            orders = orders.Where(o => o.Status == filter.Status);

        if (filter.OnlyProblems)
            orders = orders.Where(o => o.Status == InboundOrderStatus.Failed
                || o.Status == InboundOrderStatus.AwaitingApproval || o.NeedsReview);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = "%" + filter.Search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            orders = orders.Where(o => EF.Functions.ILike(o.ExternalNumber, pattern, LikeEscape)
                || (o.Reference != null && EF.Functions.ILike(o.Reference, pattern, LikeEscape)));
        }

        var page = await PaginationHelper.CreatePaginationResponseAsync(Summaries(orders), pageNumber, pageSize, ct);
        var ids = page.Items.Select(o => o.Id).ToList();

        var issues = (await _context.Set<InboundOrderIssue>().AsNoTracking()
                .Where(i => ids.Contains(i.InboundOrderId))
                .OrderBy(i => i.IsWarning)
                .ThenBy(i => i.Id)
                .Select(i => new { i.InboundOrderId, i.Message, i.IsWarning })
                .ToListAsync(ct))
            .ToLookup(i => i.InboundOrderId);

        var items = page.Items
            .Select(o => o with
            {
                // Aviso de preço numa venda que deu certo não é problema.
                Problem = issues[o.Id].FirstOrDefault(i => !i.IsWarning || o.NeedsReview)?.Message
            })
            .ToList();

        return new PagedResult<InboundSummary>(items, page.Page, page.PageSize, page.TotalCount);
    }

    public async Task<InboundDetail?> FindDetailAsync(int id, CancellationToken ct = default)
    {
        var summary = await Summaries(_context.InboundOrders.AsNoTracking().Where(o => o.Id == id)).FirstOrDefaultAsync(ct);

        if (summary is null)
            return null;

        var order = await _context.InboundOrders.AsNoTracking()
            .Where(o => o.Id == id)
            .Select(o => new
            {
                o.BuyerName, o.BuyerContact, o.BuyerAddress, o.Currency, o.PaymentCode, o.Shipping, o.Fees,
                o.ProcessedAt, o.NextAttemptAt
            })
            .FirstAsync(ct);

        var items = await (
            from item in _context.Set<InboundOrderItem>().AsNoTracking()
            join product in _context.Products.IgnoreQueryFilters() on item.ProductId equals (int?)product.Id into products
            from product in products.DefaultIfEmpty()
            where item.InboundOrderId == id
            orderby item.Line
            select new InboundItemDetail(item.Line, item.ExternalCode, item.Sku, item.Barcode, item.Name, item.Quantity,
                item.UnitPrice, item.Discount, item.ProductId, product == null ? null : product.Name))
            .ToListAsync(ct);

        var issues = await _context.Set<InboundOrderIssue>().AsNoTracking()
            .Where(i => i.InboundOrderId == id)
            .OrderBy(i => i.IsWarning)
            .ThenBy(i => i.Id)
            .Select(i => new InboundIssueDetail(i.Code, i.Message, i.Line, i.ProductId, i.IsWarning))
            .ToListAsync(ct);

        var attempts = await _context.Set<InboundOrderAttempt>().AsNoTracking()
            .Where(a => a.InboundOrderId == id)
            .OrderByDescending(a => a.Id)
            .Take(50)
            .Select(a => new InboundAttemptDetail(a.CreatedAt, a.Result, a.Code, a.Detail))
            .ToListAsync(ct);

        return new InboundDetail(summary, order.BuyerName, order.BuyerContact, order.BuyerAddress, order.Currency,
            order.PaymentCode, order.Shipping, order.Fees, order.ProcessedAt, order.NextAttemptAt, items, issues, attempts);
    }

    public void Reset() => _context.ChangeTracker.Clear();

    private IQueryable<InboundSummary> Summaries(IQueryable<InboundOrder> orders) =>
        from order in orders
        join channel in _context.SalesChannels on order.ChannelId equals channel.Id
        join company in _context.Companies on channel.CompanyId equals company.Id
        orderby order.ReceivedAt descending, order.Id descending
        select new InboundSummary(order.Id, channel.Id, channel.Name, company.Id, company.Name, order.ExternalNumber,
            order.Reference, order.Status, order.State, order.NeedsReview, order.Total, order.ReceivedAt, order.UpdatedAt,
            _context.Orders.Where(o => o.InboundOrderId == order.Id).Select(o => (int?)o.Id).FirstOrDefault());
}
