using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.Queries.Reports.InventoryReport;

/// <summary>MonthlyRatePercent é a taxa de juros ao mês usada no custo financeiro.</summary>
public sealed record InventoryReportQuery(InventoryGroupBy GroupBy, int? CompanyId, int? CategoryId, decimal? MonthlyRatePercent)
    : IRequest<Result<InventoryReportResponse>>;
