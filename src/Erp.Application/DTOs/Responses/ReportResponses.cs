using Erp.Application.DTOs.Requests;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Responses;

/// <summary>
/// Lucro, margem e markup consideram só a parte com custo conhecido; RevenueWithoutCost mostra o que ficou de fora.
/// Os percentuais de participação são sobre o total do relatório.
/// </summary>
public sealed record SalesReportRow(
    int? Id,
    string Name,
    decimal Quantity,
    decimal? QuantityPercent,
    decimal Revenue,
    decimal? RevenuePercent,
    decimal NetCost,
    decimal? Profit,
    decimal? ProfitPercent,
    decimal? MarginPercent,
    decimal? MarkupPercent,
    decimal RevenueWithoutCost,
    int? CategoryId = null);

public sealed record SalesReportResponse(SalesGroupBy GroupBy, DateOnly? From, DateOnly? To, SalesReportRow Total, List<SalesReportRow> Rows);

/// <summary>Class é nula quando não há custo para medir o lucro.</summary>
public sealed record AbcReportRow(int? Id, string Name, decimal? Value, decimal? Percent, decimal? AccumulatedPercent, string? Class);

public sealed record AbcClassSummary(string Class, int Items, decimal Value, decimal? Percent);

public sealed record AbcReportResponse(AbcMetric Metric, SalesGroupBy GroupBy, decimal Total, List<AbcClassSummary> Classes, List<AbcReportRow> Rows);

/// <summary>
/// RealCost: quanto foi pago pelo saldo. NetCost: real menos impostos recuperáveis. FinancialCost: juros simples do
/// custo real parado, proporcionais aos dias em estoque; nulo sem taxa. PotentialProfit: venda do saldo ao preço atual
/// menos o custo líquido, só para o que tem preço e custo.
/// </summary>
public sealed record InventoryReportRow(
    int? Id,
    string Name,
    decimal Quantity,
    decimal? QuantityPercent,
    decimal RealCost,
    decimal NetCost,
    decimal? NetCostPercent,
    decimal? FinancialCost,
    decimal AverageDaysInStock,
    decimal SaleValue,
    decimal PotentialProfit,
    decimal QuantityWithoutCost,
    decimal QuantityWithoutPrice);

public sealed record InventoryReportResponse(InventoryGroupBy GroupBy, decimal? MonthlyRatePercent, InventoryReportRow Total, List<InventoryReportRow> Rows);
