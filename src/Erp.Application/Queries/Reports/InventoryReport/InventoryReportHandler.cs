using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;
using Erp.Domain.Rules;

namespace Erp.Application.Queries.Reports.InventoryReport;

public sealed class InventoryReportHandler : IRequestHandler<InventoryReportQuery, Result<InventoryReportResponse>>
{
    private const decimal DaysInMonth = 30;

    private readonly IReportRepository _repository;
    private readonly ICategoryRepository _categoryRepository;

    public InventoryReportHandler(IReportRepository repository, ICategoryRepository categoryRepository)
    {
        _repository = repository;
        _categoryRepository = categoryRepository;
    }

    public async Task<Result<InventoryReportResponse>> Handle(InventoryReportQuery query, CancellationToken ct)
    {
        var categories = await ReportCategories.LoadAsync(_categoryRepository, query.CategoryId, ct);

        if (categories.IsFailure)
            return Result<InventoryReportResponse>.Fail(categories.Error, categories.ErrorType);

        var positions = await _repository.ListStockPositionsAsync(query.CompanyId, categories.Value!.Filter, ct);

        return Result<InventoryReportResponse>.Ok(Build(query, positions, categories.Value, DateTime.UtcNow));
    }

    internal static InventoryReportResponse Build(InventoryReportQuery query, IReadOnlyCollection<StockPosition> positions,
        ReportCategories categories, DateTime now)
    {
        var total = Sum(positions, query.MonthlyRatePercent, now);

        var rows = positions
            .GroupBy(p => KeyOf(p, query.GroupBy, categories))
            .Select(g => ToRow(g.Key, Sum(g, query.MonthlyRatePercent, now), total))
            .OrderByDescending(r => r.NetCost)
            .ThenBy(r => r.Name, StringComparer.Ordinal)
            .ThenBy(r => r.Id)
            .ToList();

        return new InventoryReportResponse(query.GroupBy, query.MonthlyRatePercent,
            ToRow(new ReportKey(null, "Total"), total, total), rows);
    }

    private static ReportKey KeyOf(StockPosition position, InventoryGroupBy groupBy, ReportCategories categories) => groupBy switch
    {
        InventoryGroupBy.Category => categories.KeyFor(position.CategoryId, CategoryLevel.Category),
        InventoryGroupBy.Section => categories.KeyFor(position.CategoryId, CategoryLevel.Section),
        InventoryGroupBy.Department => categories.KeyFor(position.CategoryId, CategoryLevel.Department),
        InventoryGroupBy.Brand => new ReportKey(null, position.Brand ?? "Sem marca"),
        InventoryGroupBy.Company => new ReportKey(position.CompanyId, position.CompanyName),
        _ => new ReportKey(position.ProductId, position.ProductName)
    };

    private sealed record Totals(decimal Quantity, decimal Real, decimal Net, decimal? Financial, decimal QuantityDays,
        decimal Sale, decimal Profit, decimal WithoutCost, decimal WithoutPrice);

    private static Totals Sum(IEnumerable<StockPosition> positions, decimal? monthlyRate, DateTime now)
    {
        decimal quantity = 0, real = 0, net = 0, financial = 0, quantityDays = 0, sale = 0, profit = 0, withoutCost = 0, withoutPrice = 0;

        foreach (var position in positions)
        {
            var days = position.AverageEntryAt is DateTime entry ? (decimal)Math.Max(0, (now - entry).TotalDays) : 0;
            var realValue = position.Quantity * (position.RealCost ?? 0);

            quantity += position.Quantity;
            quantityDays += position.Quantity * days;
            real += realValue;
            net += position.Quantity * (position.NetCost ?? 0);
            financial += realValue * (monthlyRate ?? 0) / 100 * days / DaysInMonth;
            sale += position.Quantity * (position.CurrentPrice ?? 0);

            if (position.NetCost is null)
                withoutCost += position.Quantity;

            if (position.CurrentPrice is null)
                withoutPrice += position.Quantity;

            if (position.CurrentPrice is decimal price && position.NetCost is decimal cost)
                profit += position.Quantity * (price - cost);
        }

        return new Totals(quantity, real, net, monthlyRate is null ? null : financial, quantityDays, sale, profit, withoutCost, withoutPrice);
    }

    private static InventoryReportRow ToRow(ReportKey key, Totals row, Totals total) => new(
        key.Id,
        key.Name,
        row.Quantity,
        PriceMath.Percent(row.Quantity, total.Quantity),
        Money(row.Real),
        Money(row.Net),
        PriceMath.Percent(row.Net, total.Net),
        row.Financial is decimal financial ? Money(financial) : null,
        row.Quantity == 0 ? 0 : decimal.Round(row.QuantityDays / row.Quantity, 1),
        Money(row.Sale),
        Money(row.Profit),
        row.WithoutCost,
        row.WithoutPrice);

    private static decimal Money(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}
