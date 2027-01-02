using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Purchases.FindAllPurchase;

public sealed record FindAllPurchaseQuery() : PagedRequest, IRequest<Result<PaginationResponse<PurchaseResponse>>>
{
    public int? CompanyId { get; init; }
    public int? SupplierId { get; init; }
    public int? ProductId { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
    public bool WithoutReceipt { get; init; }
}
