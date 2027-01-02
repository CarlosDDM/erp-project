using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Controllers;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Products.FindAllProduct;
using Erp.Application.Queries.Products.FindProductByBarcode;
using Erp.Pdv.Api.Responses;

namespace Erp.Pdv.Api.Controllers;

/// <summary>Os produtos da prateleira e da busca do caixa. Só leitura.</summary>
public sealed class ProductController : ApiControllerBase
{
    public ProductController(IMediator mediator) : base(mediator)
    {
    }

    [HttpGet]
    [ProducesResponseType<PaginationResponse<PdvProductResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetAll([FromQuery] FindPdvProductRequest request, CancellationToken ct = default)
        => SendProductQueryAsync(
            new FindAllProductQuery
            {
                Page = request.Page,
                PageSize = request.PageSize,
                CompanyId = request.CompanyId,
                Search = request.Search,
                CategoryId = request.CategoryId
            },
            ct,
            page => Ok(new PaginationResponse<PdvProductResponse>(
                page.Items.Select(PdvProductResponse.From).ToList(), page.Page, page.PageSize, page.TotalCount)));

    [HttpGet("barcode/{barcode}")]
    [ProducesResponseType<PdvProductResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetByBarcode([FromRoute] string barcode, [FromQuery] int? companyId = null,
        CancellationToken ct = default)
        => SendProductQueryAsync(new FindProductByBarcodeQuery(barcode, companyId), ct,
            product => Ok(PdvProductResponse.From(product)));
}
