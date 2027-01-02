using Microsoft.EntityFrameworkCore;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Inputs;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;
using Erp.Infra.Data.Context;

namespace Erp.Infra.Data.Repositories;

public sealed class ReportRepository : IReportRepository
{
    private readonly ErpDbContext _context;

    public ReportRepository(ErpDbContext context)
    {
        _context = context;
    }

    public async Task<List<SalesAggregate>> SumSalesAsync(SalesDimension dimension, SalesFilter filter, string timeZoneId,
        CancellationToken ct = default)
    {
        var lines = SaleLines(filter);

        var groups = dimension switch
        {
            SalesDimension.Product => lines.GroupBy(l => new GroupKey { Id = l.ProductId, Name = l.ProductName, CategoryId = l.CategoryId }),
            SalesDimension.CategoryNode => lines.GroupBy(l => new GroupKey { Id = l.CategoryId }),
            SalesDimension.Brand => lines.GroupBy(l => new GroupKey { Name = l.Brand }),
            SalesDimension.Company => lines.GroupBy(l => new GroupKey { Id = l.CompanyId, Name = l.CompanyName }),
            SalesDimension.User => lines.GroupBy(l => new GroupKey { Id = l.UserId, Name = l.UserName }),
            SalesDimension.Day => lines.GroupBy(l => new GroupKey
            {
                Day = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(l.PaidAt, timeZoneId).Date
            }),
            _ => throw new ArgumentOutOfRangeException(nameof(dimension), dimension, null)
        };

        return await groups
            .Select(g => new SalesAggregate
            {
                Id = g.Key.Id,
                Name = g.Key.Name,
                CategoryId = g.Key.CategoryId,
                Day = g.Key.Day,
                Quantity = g.Sum(l => l.Quantity),
                Revenue = g.Sum(l => l.Revenue),
                NetCost = g.Sum(l => l.CostedQuantity * (l.UnitNetCost ?? 0)),
                RevenueWithoutCost = g.Sum(l => l.UnitNetCost == null ? l.Revenue : 0)
            })
            .ToListAsync(ct);
    }

    public async Task<List<StockPosition>> ListStockPositionsAsync(int? companyId = null,
        IReadOnlyCollection<int>? categoryIds = null, CancellationToken ct = default)
    {
        var stocks = _context.Stocks.AsNoTracking().Where(s => s.Quantity > 0);
        var products = _context.Products.IgnoreQueryFilters().AsNoTracking();

        if (companyId is not null)
            stocks = stocks.Where(s => s.CompanyId == companyId);

        if (categoryIds is not null)
            products = products.Where(p => p.CategoryId != null && categoryIds.Contains(p.CategoryId.Value));

        var query =
            from stock in stocks
            join product in products on stock.ProductId equals product.Id
            join company in _context.Companies on stock.CompanyId equals company.Id
            select new StockPosition(product.Id, product.Name, product.Brand, product.CategoryId, company.Id, company.Name,
                stock.Quantity, stock.RealCost, stock.NetCost, stock.AverageEntryAt,
                _context.SellingPrices
                    .Where(p => p.ProductId == product.Id
                        && (p.CompanyId == null
                            || p.CompanyId == company.Id
                            || (company.ParentCompanyId != null && p.CompanyId == company.ParentCompanyId)))
                    .OrderByDescending(p => p.CreatedAt)
                    .ThenByDescending(p => p.Id)
                    .Select(p => (decimal?)p.Price)
                    .FirstOrDefault());

        return await query.ToListAsync(ct);
    }

    private IQueryable<SaleLine> SaleLines(SalesFilter filter)
    {
        var orders = _context.Orders.AsNoTracking().Where(o => o.Status == OrderStatus.Approved && o.PaidAt != null);
        var products = _context.Products.IgnoreQueryFilters().AsNoTracking();

        if (filter.From is not null)
            orders = orders.Where(o => o.PaidAt >= filter.From);

        if (filter.To is not null)
            orders = orders.Where(o => o.PaidAt < filter.To);

        if (filter.CompanyId is not null)
            orders = orders.Where(o => o.CompanyId == filter.CompanyId);

        if (filter.UserId is not null)
            orders = orders.Where(o => o.UserId == filter.UserId);

        if (filter.ProductId is not null)
            products = products.Where(p => p.Id == filter.ProductId);

        if (!string.IsNullOrWhiteSpace(filter.Brand))
        {
            var brand = filter.Brand.Trim().ToLowerInvariant();
            products = products.Where(p => p.Brand != null && p.Brand.ToLower() == brand);
        }

        if (filter.CategoryIds is not null)
            products = products.Where(p => p.CategoryId != null && filter.CategoryIds.Contains(p.CategoryId.Value));

        var returns = _context.Set<DevolutionItem>()
            .Where(d => d.Status == DevolutionItemStatus.Approved)
            .GroupBy(d => d.OrderItemId)
            .Select(g => new
            {
                OrderItemId = g.Key,
                Quantity = g.Sum(d => d.Quantity),
                Refund = g.Sum(d => d.RefundAmount),
                Restocked = g.Sum(d => d.ReturnToStock ? d.Quantity : 0)
            });

        return
            from order in orders
            join item in _context.Set<OrderItem>() on order.Id equals item.OrderId
            join product in products on item.ProductId equals product.Id
            join company in _context.Companies on order.CompanyId equals company.Id
            join user in _context.Users on order.UserId equals user.Id
            join returned in returns on item.Id equals returned.OrderItemId into itemReturns
            from returned in itemReturns.DefaultIfEmpty()
            select new SaleLine
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Brand = product.Brand,
                CategoryId = product.CategoryId,
                CompanyId = company.Id,
                CompanyName = company.Name,
                UserId = user.Id,
                UserName = user.Name,
                PaidAt = order.PaidAt!.Value,
                Quantity = item.Quantity - ((decimal?)returned.Quantity ?? 0),
                // O preço é o de cada embalagem: multiplicar antes de dividir mantém a conta exata.
                Revenue = Math.Round(item.Quantity * item.UnitPrice / item.PackageUnits, 2) - item.Discount
                    - ((decimal?)returned.Refund ?? 0),
                // Item devolvido que não voltou ao estoque é perda: o custo continua contando.
                CostedQuantity = item.Quantity - ((decimal?)returned.Restocked ?? 0),
                UnitNetCost = item.UnitNetCost
            };
    }

    private sealed class SaleLine
    {
        public int ProductId { get; init; }
        public string ProductName { get; init; } = string.Empty;
        public string? Brand { get; init; }
        public int? CategoryId { get; init; }
        public int CompanyId { get; init; }
        public string CompanyName { get; init; } = string.Empty;
        public int UserId { get; init; }
        public string UserName { get; init; } = string.Empty;
        public DateTime PaidAt { get; init; }
        public decimal Quantity { get; init; }
        public decimal Revenue { get; init; }
        public decimal CostedQuantity { get; init; }
        public decimal? UnitNetCost { get; init; }
    }

    private sealed record GroupKey
    {
        public int? Id { get; init; }
        public string? Name { get; init; }
        public int? CategoryId { get; init; }
        public DateTime? Day { get; init; }
    }
}
