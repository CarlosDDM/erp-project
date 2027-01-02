using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Reports.SalesReport;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Rules;

namespace Erp.Application.Queries.Reports.AbcReport;

public sealed class AbcReportHandler : IRequestHandler<AbcReportQuery, Result<AbcReportResponse>>
{
    private readonly ISender _sender;

    public AbcReportHandler(ISender sender)
    {
        _sender = sender;
    }

    public async Task<Result<AbcReportResponse>> Handle(AbcReportQuery query, CancellationToken ct)
    {
        var sales = await _sender.Send(new SalesReportQuery(query.GroupBy, query.Filter), ct);

        return sales.IsFailure
            ? Result<AbcReportResponse>.Fail(sales.Error, sales.ErrorType)
            : Result<AbcReportResponse>.Ok(Classify(query, sales.Value!.Rows));
    }

    internal static AbcReportResponse Classify(AbcReportQuery query, IEnumerable<SalesReportRow> sales)
    {
        var items = sales
            .Select(r => (Row: r, Value: ValueOf(r, query.Metric)))
            .OrderByDescending(i => i.Value ?? decimal.MinValue)
            .ThenBy(i => i.Row.Name, StringComparer.Ordinal)
            .ToList();

        // Prejuízos e zerados não reduzem o total: entram direto na classe C.
        var total = items.Sum(i => Math.Max(0, i.Value ?? 0));
        var accumulated = 0m;
        var rows = new List<AbcReportRow>(items.Count);

        foreach (var (row, value) in items)
        {
            // A classe depende do acumulado antes do item, para quem cruza o limite ficar na classe de cima.
            var before = total == 0 ? 100 : accumulated / total * 100;
            accumulated += Math.Max(0, value ?? 0);

            var abc = value is null ? null
                : value <= 0 ? "C"
                : before < query.LimitA ? "A"
                : before < query.LimitB ? "B"
                : "C";

            rows.Add(new AbcReportRow(row.Id, row.Name, value,
                value is decimal v ? PriceMath.Percent(v, total) : null,
                value is null ? null : PriceMath.Percent(accumulated, total),
                abc));
        }

        var classes = new[] { "A", "B", "C" }
            .Select(c => (Class: c, Items: rows.Where(r => r.Class == c).ToList()))
            .Select(c => new AbcClassSummary(c.Class, c.Items.Count, c.Items.Sum(r => r.Value ?? 0),
                PriceMath.Percent(c.Items.Sum(r => r.Value ?? 0), total)))
            .ToList();

        return new AbcReportResponse(query.Metric, query.GroupBy, total, classes, rows);
    }

    private static decimal? ValueOf(SalesReportRow row, AbcMetric metric) => metric switch
    {
        AbcMetric.Profit => row.Profit,
        AbcMetric.Quantity => row.Quantity,
        _ => row.Revenue
    };
}
