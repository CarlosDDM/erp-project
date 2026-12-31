using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Suppliers.FindAllSupplier;

public sealed record FindAllSupplierQuery() : PagedRequest, IRequest<Result<PaginationResponse<SupplierResponse>>>
{
    public string? Search { get; init; }
    public bool IncludeDisabled { get; init; }
}
