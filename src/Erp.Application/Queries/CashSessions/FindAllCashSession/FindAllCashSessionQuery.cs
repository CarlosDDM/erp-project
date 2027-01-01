using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.Queries.CashSessions.FindAllCashSession;

public sealed record FindAllCashSessionQuery() : PagedRequest, IRequest<Result<PaginationResponse<CashSessionSummaryResponse>>>
{
    public int? CompanyId { get; init; }
    public int? UserId { get; init; }
    public CashSessionStatus? Status { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
}
