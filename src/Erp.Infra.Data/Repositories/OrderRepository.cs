using Microsoft.EntityFrameworkCore;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;
using Erp.Infra.Data.Context;
using Erp.Infra.Data.Helpers;

namespace Erp.Infra.Data.Repositories;

public sealed class OrderRepository : IOrderRepository
{
    private readonly ErpDbContext _context;

    public OrderRepository(ErpDbContext context)
    {
        _context = context;
    }

    public void Add(Order order)
    {
        _context.Orders.Add(order);
    }

    public async Task<Order?> FindForUpdateAsync(int id, CancellationToken ct = default)
    {
        // Consultas separadas evitam multiplicar itens x pagamentos x devoluções.
        return await _context.Orders
            .Include(o => o.OrderItems)
            .Include(o => o.OrderPayments)
            .Include(o => o.Devolutions)
                .ThenInclude(d => d.DevolutionItems)
            .AsSplitQuery()
            .FirstOrDefaultAsync(o => o.Id == id, ct);
    }

    public async Task<OrderDetail?> FindDetailAsync(int id, CancellationToken ct = default)
    {
        var order = await Summaries(_context.Orders.AsNoTracking().Where(o => o.Id == id))
            .FirstOrDefaultAsync(ct);

        if (order is null)
            return null;

        // O histórico precisa mostrar também produtos excluídos.
        var items = await (
            from item in _context.Set<OrderItem>().AsNoTracking()
            join product in _context.Products.IgnoreQueryFilters() on item.ProductId equals product.Id
            where item.OrderId == id
            orderby item.Id
            select new OrderItemDetail(item.Id, product.Id, product.Name, product.Barcode, item.Quantity, item.UnitPrice,
                item.Discount, item.PackagingId, item.PackagingName, item.PackageUnits, product.SaleMultiple))
            .ToListAsync(ct);

        var payments = await _context.Set<OrderPayment>()
            .AsNoTracking()
            .Where(p => p.OrderId == id)
            .OrderBy(p => p.Id)
            .Select(p => new OrderPaymentDetail(p.Id, p.PaymentMethod, p.Amount, p.ReceivedAmount))
            .ToListAsync(ct);

        return new OrderDetail(order, items, payments);
    }

    public async Task<PagedResult<OrderSummary>> ListAllAsync(int pageNumber, int pageSize, int? companyId = null, int? userId = null,
        OrderStatus? status = null, DateTime? from = null, DateTime? to = null, OrderPaymentMethod? paymentMethod = null,
        CancellationToken ct = default)
    {
        var orders = Filter(companyId, userId, status, from, to, paymentMethod);
        var page = await PaginationHelper.CreatePaginationResponseAsync(Summaries(orders), pageNumber, pageSize, ct);
        var ids = page.Items.Select(o => o.Id).ToList();

        // Uma consulta para a página inteira, e não uma por venda.
        var payments = (await _context.Set<OrderPayment>().AsNoTracking()
                .Where(p => ids.Contains(p.OrderId))
                .OrderBy(p => p.Id)
                .Select(p => new { p.OrderId, p.PaymentMethod })
                .ToListAsync(ct))
            .ToLookup(p => p.OrderId, p => p.PaymentMethod);

        var returned = (await _context.Devolutions.AsNoTracking()
                .Where(d => ids.Contains(d.OrderId)
                    && d.DevolutionItems.Any(i => i.Status != DevolutionItemStatus.Canceled))
                .Select(d => d.OrderId)
                .ToListAsync(ct))
            .ToHashSet();

        var items = page.Items
            .Select(o => o with { PaymentMethods = payments[o.Id].Distinct().ToList(), HasDevolution = returned.Contains(o.Id) })
            .ToList();

        return new PagedResult<OrderSummary>(items, page.Page, page.PageSize, page.TotalCount);
    }

    public Task<decimal> SumApprovedAsync(int? companyId = null, int? userId = null, OrderStatus? status = null,
        DateTime? from = null, DateTime? to = null, OrderPaymentMethod? paymentMethod = null, CancellationToken ct = default)
        => Filter(companyId, userId, status, from, to, paymentMethod)
            .Where(o => o.Status == OrderStatus.Approved)
            .SumAsync(o => o.Amount, ct);

    private IQueryable<Order> Filter(int? companyId, int? userId, OrderStatus? status, DateTime? from, DateTime? to,
        OrderPaymentMethod? paymentMethod)
    {
        var orders = _context.Orders.AsNoTracking();

        if (companyId is not null)
            orders = orders.Where(o => o.CompanyId == companyId);

        if (userId is not null)
            orders = orders.Where(o => o.UserId == userId);

        if (status is not null)
            orders = orders.Where(o => o.Status == status);

        if (from is not null)
            orders = orders.Where(o => o.CreatedAt >= from);

        if (to is not null)
            orders = orders.Where(o => o.CreatedAt <= to);

        if (paymentMethod is not null)
            orders = orders.Where(o => _context.Set<OrderPayment>()
                .Any(p => p.OrderId == o.Id && p.PaymentMethod == paymentMethod));

        return orders;
    }

    private IQueryable<OrderSummary> Summaries(IQueryable<Order> orders) =>
        from order in orders
        join company in _context.Companies on order.CompanyId equals company.Id
        join user in _context.Users on order.UserId equals user.Id
        orderby order.CreatedAt descending, order.Id descending
        select new OrderSummary(order.Id, company.Id, company.Name, user.Id, user.Name, order.Amount, order.Status,
            order.CreatedAt, order.UpdatedAt, order.PaidAt, order.CanceledAt, order.CancelReason)
        {
            ChannelName = _context.SalesChannels.Where(c => c.Id == order.ChannelId).Select(c => c.Name).FirstOrDefault()
        };

    public async Task MarkInboundCanceledAsync(int inboundOrderId, CancellationToken ct = default)
        => (await _context.InboundOrders.FirstOrDefaultAsync(o => o.Id == inboundOrderId, ct))?.MarkSaleCanceled(DateTime.UtcNow);
}
