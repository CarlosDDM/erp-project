using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.FindAllProduct;

public sealed record FindAllProductQuery() : PagedRequest, IRequest<Result<PaginationResponse<ProductResponse>>>
{
    public int? CompanyId { get; init; }
}
