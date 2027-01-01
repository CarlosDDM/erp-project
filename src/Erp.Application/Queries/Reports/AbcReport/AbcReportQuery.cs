using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.Queries.Reports.AbcReport;

/// <summary>LimitA e LimitB são os percentuais acumulados em que terminam as classes A e B.</summary>
public sealed record AbcReportQuery(AbcMetric Metric, SalesGroupBy GroupBy, decimal LimitA, decimal LimitB, SalesReportFilter Filter)
    : IRequest<Result<AbcReportResponse>>;
