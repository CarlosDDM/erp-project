using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.Queries.Orders.FindAllOrder;

public sealed record FindAllOrderQuery() : PagedRequest, IRequest<Result<PaginationResponse<OrderSummaryResponse>>>
{
    public int? CompanyId { get; init; }
    public int? UserId { get; init; }
    public OrderStatus? Status { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
}
