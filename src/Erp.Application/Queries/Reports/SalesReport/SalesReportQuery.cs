using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.Queries.Reports.SalesReport;

public sealed record SalesReportQuery(SalesGroupBy GroupBy, SalesReportFilter Filter) : IRequest<Result<SalesReportResponse>>;
