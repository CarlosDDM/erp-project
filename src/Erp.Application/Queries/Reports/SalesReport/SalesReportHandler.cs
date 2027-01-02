using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Services;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Inputs;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;
using Erp.Domain.Rules;

namespace Erp.Application.Queries.Reports.SalesReport;

public sealed class SalesReportHandler : IRequestHandler<SalesReportQuery, Result<SalesReportResponse>>
{
    private readonly IReportRepository _repository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly StoreCalendar _calendar;

    public SalesReportHandler(IReportRepository repository, ICategoryRepository categoryRepository, StoreCalendar calendar)
    {
        _repository = repository;
        _categoryRepository = categoryRepository;
        _calendar = calendar;
    }

    public async Task<Result<SalesReportResponse>> Handle(SalesReportQuery query, CancellationToken ct)
    {
        var request = query.Filter;
        var categories = await ReportCategories.LoadAsync(_categoryRepository, request.CategoryId, ct);

        if (categories.IsFailure)
            return Result<SalesReportResponse>.Fail(categories.Error, categories.ErrorType);

        var filter = new SalesFilter(
            request.From is DateOnly from ? _calendar.StartOfDay(from) : null,
            request.To is DateOnly to ? _calendar.StartOfDay(to.AddDays(1)) : null,
            request.CompanyId,
            request.UserId,
            request.ProductId,
            request.Brand,
            categories.Value!.Filter);

        var sales = await _repository.SumSalesAsync(DimensionOf(query.GroupBy), filter, _calendar.TimeZoneId, ct);

        var groups = sales
            .GroupBy(s => KeyOf(s, query.GroupBy, categories.Value))
            .Select(g => (g.Key, Sales: Sum(g)))
            .ToList();

        var total = Sum(sales);
        var categoryOf = query.GroupBy == SalesGroupBy.Product
            ? sales.Where(s => s.Id is not null).GroupBy(s => s.Id!.Value).ToDictionary(g => g.Key, g => g.First().CategoryId)
            : [];
        var rows = groups.Select(g => ToRow(g.Key, g.Sales, total) with
        {
            CategoryId = g.Key.Id is int id ? categoryOf.GetValueOrDefault(id) : null
        });

        rows = query.GroupBy is SalesGroupBy.Day or SalesGroupBy.Month
            ? rows.OrderBy(r => r.Name, StringComparer.Ordinal)
            : rows.OrderByDescending(r => r.Revenue).ThenBy(r => r.Name, StringComparer.Ordinal).ThenBy(r => r.Id);

        return Result<SalesReportResponse>.Ok(new SalesReportResponse(
            query.GroupBy, request.From, request.To, ToRow(new ReportKey(null, "Total"), total, total), rows.ToList()));
    }

    private static SalesDimension DimensionOf(SalesGroupBy groupBy) => groupBy switch
    {
        SalesGroupBy.Product => SalesDimension.Product,
        SalesGroupBy.Brand => SalesDimension.Brand,
        SalesGroupBy.Company => SalesDimension.Company,
        SalesGroupBy.User => SalesDimension.User,
        SalesGroupBy.Day or SalesGroupBy.Month => SalesDimension.Day,
        _ => SalesDimension.CategoryNode
    };

    private static ReportKey KeyOf(SalesAggregate sale, SalesGroupBy groupBy, ReportCategories categories) => groupBy switch
    {
        SalesGroupBy.Category => categories.KeyFor(sale.Id, CategoryLevel.Category),
        SalesGroupBy.Section => categories.KeyFor(sale.Id, CategoryLevel.Section),
        SalesGroupBy.Department => categories.KeyFor(sale.Id, CategoryLevel.Department),
        SalesGroupBy.Day => new ReportKey(null, $"{sale.Day:yyyy-MM-dd}"),
        SalesGroupBy.Month => new ReportKey(null, $"{sale.Day:yyyy-MM}"),
        SalesGroupBy.Brand => new ReportKey(null, sale.Name ?? "Sem marca"),
        _ => new ReportKey(sale.Id, sale.Name ?? string.Empty)
    };

    private static SalesAggregate Sum(IEnumerable<SalesAggregate> sales)
    {
        var list = sales.ToList();

        return new SalesAggregate
        {
            Quantity = list.Sum(s => s.Quantity),
            Revenue = list.Sum(s => s.Revenue),
            NetCost = list.Sum(s => s.NetCost),
            RevenueWithoutCost = list.Sum(s => s.RevenueWithoutCost)
        };
    }

    private static SalesReportRow ToRow(ReportKey key, SalesAggregate sale, SalesAggregate total)
    {
        var cost = Money(sale.NetCost);
        var profit = Profit(sale);
        var costedRevenue = sale.Revenue - sale.RevenueWithoutCost;

        return new SalesReportRow(
            key.Id,
            key.Name,
            sale.Quantity,
            PriceMath.Percent(sale.Quantity, total.Quantity),
            sale.Revenue,
            PriceMath.Percent(sale.Revenue, total.Revenue),
            cost,
            profit,
            profit is decimal p && Profit(total) is decimal all ? PriceMath.Percent(p, all) : null,
            profit is null ? null : PriceMath.Margin(costedRevenue, cost),
            profit is null ? null : PriceMath.Markup(costedRevenue, cost),
            sale.RevenueWithoutCost);
    }

    // Nada com custo conhecido: lucro desconhecido, e não igual à receita.
    private static decimal? Profit(SalesAggregate sale)
    {
        var costedRevenue = sale.Revenue - sale.RevenueWithoutCost;
        return costedRevenue == 0 && sale.NetCost == 0 && sale.RevenueWithoutCost != 0 ? null : costedRevenue - Money(sale.NetCost);
    }

    private static decimal Money(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}
