using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Controllers;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Pricing.FindAllPricing;
using Erp.Application.Queries.Pricing.FindPricing;

namespace Erp.Api.Controllers;

/// <summary>Custo, markup, margem e preço recomendado. Só consulta: o preço é alterado em SellingPrice.</summary>
public sealed class PricingController : ApiControllerBase
{
    public PricingController(IMediator mediator) : base(mediator)
    {
    }

    [HttpGet]
    [ProducesResponseType<PaginationResponse<PricingResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetAll([FromQuery] FindAllPricingRequest request, CancellationToken ct = default)
        => SendAsync(
            new FindAllPricingQuery
            {
                Page = request.Page,
                PageSize = request.PageSize,
                CompanyId = request.CompanyId,
                CategoryId = request.CategoryId,
                Search = request.Search,
                OnlyBelowRecommended = request.OnlyBelowRecommended
            },
            ct);

    [HttpGet("{productId:int}")]
    [ProducesResponseType<PricingResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> Get([FromRoute] int productId, [FromQuery] int companyId, [FromQuery] decimal? markupPercent = null,
        CancellationToken ct = default)
        => SendAsync(new FindPricingQuery(productId, companyId, markupPercent), ct);
}
