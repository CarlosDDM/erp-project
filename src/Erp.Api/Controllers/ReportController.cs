using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Controllers;
using Erp.Api.Responses;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Reports.AbcReport;
using Erp.Application.Queries.Reports.InventoryReport;
using Erp.Application.Queries.Reports.SalesReport;
using Erp.Domain.Enums;

namespace Erp.Api.Controllers;

/// <summary>Cada relatório tem uma versão em /csv, com os mesmos filtros.</summary>
public sealed class ReportController : ApiControllerBase
{
    public ReportController(IMediator mediator) : base(mediator)
    {
    }

    [HttpGet("sales")]
    [ProducesResponseType<SalesReportResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> Sales([FromQuery] SalesReportFilter filter, [FromQuery] SalesGroupBy groupBy = SalesGroupBy.Product,
        CancellationToken ct = default)
        => SendAsync(new SalesReportQuery(groupBy, filter), ct);

    [HttpGet("sales/csv")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "text/csv")]
    public Task<IActionResult> SalesCsv([FromQuery] SalesReportFilter filter, [FromQuery] SalesGroupBy groupBy = SalesGroupBy.Product,
        CancellationToken ct = default)
        => SendAsync(new SalesReportQuery(groupBy, filter), ct, report => Csv("vendas",
            ["Id", "Nome", "Quantidade", "% quantidade", "Faturamento", "% faturamento", "Custo líquido", "Lucro", "% lucro",
                "Margem %", "Markup %", "Faturamento sem custo"],
            report.Rows.Append(report.Total).Select(r => new object?[]
            {
                r.Id, r.Name, r.Quantity, r.QuantityPercent, r.Revenue, r.RevenuePercent, r.NetCost, r.Profit, r.ProfitPercent,
                r.MarginPercent, r.MarkupPercent, r.RevenueWithoutCost
            })));

    [HttpGet("abc")]
    [ProducesResponseType<AbcReportResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> Abc([FromQuery] SalesReportFilter filter, [FromQuery] AbcMetric metric = AbcMetric.Revenue,
        [FromQuery] SalesGroupBy groupBy = SalesGroupBy.Product, [FromQuery] decimal limitA = 80, [FromQuery] decimal limitB = 95,
        CancellationToken ct = default)
        => SendAsync(new AbcReportQuery(metric, groupBy, limitA, limitB, filter), ct);

    [HttpGet("abc/csv")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "text/csv")]
    public Task<IActionResult> AbcCsv([FromQuery] SalesReportFilter filter, [FromQuery] AbcMetric metric = AbcMetric.Revenue,
        [FromQuery] SalesGroupBy groupBy = SalesGroupBy.Product, [FromQuery] decimal limitA = 80, [FromQuery] decimal limitB = 95,
        CancellationToken ct = default)
        => SendAsync(new AbcReportQuery(metric, groupBy, limitA, limitB, filter), ct, report => Csv("curva-abc",
            ["Id", "Nome", "Valor", "%", "% acumulado", "Classe"],
            report.Rows.Select(r => new object?[] { r.Id, r.Name, r.Value, r.Percent, r.AccumulatedPercent, r.Class })));

    [HttpGet("inventory")]
    [ProducesResponseType<InventoryReportResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> Inventory([FromQuery] int? companyId = null, [FromQuery] int? categoryId = null,
        [FromQuery] decimal? monthlyRatePercent = null, [FromQuery] InventoryGroupBy groupBy = InventoryGroupBy.Product,
        CancellationToken ct = default)
        => SendAsync(new InventoryReportQuery(groupBy, companyId, categoryId, monthlyRatePercent), ct);

    [HttpGet("inventory/csv")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "text/csv")]
    public Task<IActionResult> InventoryCsv([FromQuery] int? companyId = null, [FromQuery] int? categoryId = null,
        [FromQuery] decimal? monthlyRatePercent = null, [FromQuery] InventoryGroupBy groupBy = InventoryGroupBy.Product,
        CancellationToken ct = default)
        => SendAsync(new InventoryReportQuery(groupBy, companyId, categoryId, monthlyRatePercent), ct, report => Csv("estoque",
            ["Id", "Nome", "Quantidade", "% quantidade", "Custo real", "Custo líquido", "% custo líquido", "Custo financeiro",
                "Dias em estoque", "Valor de venda", "Lucro potencial", "Quantidade sem custo", "Quantidade sem preço"],
            report.Rows.Append(report.Total).Select(r => new object?[]
            {
                r.Id, r.Name, r.Quantity, r.QuantityPercent, r.RealCost, r.NetCost, r.NetCostPercent, r.FinancialCost,
                r.AverageDaysInStock, r.SaleValue, r.PotentialProfit, r.QuantityWithoutCost, r.QuantityWithoutPrice
            })));

    private FileContentResult Csv(string name, string[] header, IEnumerable<object?[]> rows)
        => File(CsvFile.Write(header, rows), "text/csv; charset=utf-8", $"{name}.csv");
}
