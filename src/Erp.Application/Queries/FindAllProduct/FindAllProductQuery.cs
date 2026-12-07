using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;

namespace Erp.Application.Queries.FindAllProduct;

public sealed record FindAllProductQuery() : PagedRequest, IRequest<PaginationResponse<ProductResponse>>;
