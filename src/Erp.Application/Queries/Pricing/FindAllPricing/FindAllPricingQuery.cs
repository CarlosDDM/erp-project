using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Pricing.FindAllPricing;

public sealed record FindAllPricingQuery : PagedRequest, IRequest<Result<PaginationResponse<PricingResponse>>>
{
    public int CompanyId { get; init; }
    public int? CategoryId { get; init; }
    public string? Search { get; init; }
    public bool OnlyBelowRecommended { get; init; }
}
