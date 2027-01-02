using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.Queries.Receipts;

public sealed record FindReceiptQuery(int Id) : IRequest<Result<ReceiptResponse>>;

public sealed record FindAllReceiptQuery : PagedRequest, IRequest<Result<PaginationResponse<ReceiptListResponse>>>
{
    public int? CompanyId { get; init; }
    public int? SupplierId { get; init; }
    public GoodsReceiptStatus? Status { get; init; }
}
