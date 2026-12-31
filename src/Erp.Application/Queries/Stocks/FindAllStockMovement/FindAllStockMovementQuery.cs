using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.Queries.Stocks.FindAllStockMovement;

public sealed record FindAllStockMovementQuery() : PagedRequest, IRequest<Result<PaginationResponse<StockMovementResponse>>>
{
    public int? CompanyId { get; init; }
    public int? ProductId { get; init; }
    public StockMovementType? Type { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
}
