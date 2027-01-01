using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Devolutions.FindAllDevolution;

public sealed record FindAllDevolutionQuery() : PagedRequest, IRequest<Result<PaginationResponse<DevolutionSummaryResponse>>>
{
    public int? OrderId { get; init; }
    public int? CompanyId { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
    public bool OnlyPending { get; init; }
}
