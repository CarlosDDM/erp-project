using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Controllers;
using Erp.Api.Common.Responses;
using Erp.Application.Commands.Products.Packagings.CreatePackaging;
using Erp.Application.Commands.Products.Packagings.DeletePackaging;
using Erp.Application.Commands.Products.Packagings.SetPackagingPrice;
using Erp.Application.Commands.Products.Packagings.SetSaleMultiple;
using Erp.Application.Commands.Products.Packagings.UpdatePackaging;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;

namespace Erp.Api.Controllers;

/// <summary>Embalagens e múltiplo de venda de um produto. Os dados saem junto com o produto.</summary>
[Route("api/Product/{productId:int}")]
public sealed class ProductPackagingController : ApiControllerBase
{
    public ProductPackagingController(IMediator mediator) : base(mediator)
    {
    }

    [HttpPut("sale-multiple")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> SetSaleMultiple([FromRoute] int productId, [FromBody] SetSaleMultipleRequest request,
        CancellationToken ct = default)
        => SendAsync(new SetSaleMultipleCommand(productId, request.Multiple), ct);

    [HttpPost("packagings")]
    [ProducesResponseType<PackagingCreatedResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Create([FromRoute] int productId, [FromBody] CreatePackagingRequest request,
        CancellationToken ct = default)
        => SendAsync(
            new CreatePackagingCommand(productId, request.Name, request.Units, request.Barcode, request.Price, request.CompanyId),
            ct,
            id => StatusCode(StatusCodes.Status201Created, new PackagingCreatedResponse(id)));

    [HttpPut("packagings/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Update([FromRoute] int productId, [FromRoute] int id,
        [FromBody] UpdatePackagingRequest request, CancellationToken ct = default)
        => SendAsync(
            new UpdatePackagingCommand(productId, id, request.Name, request.Units, request.Barcode, request.IsActive), ct);

    [HttpPut("packagings/{id:int}/price")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> SetPrice([FromRoute] int productId, [FromRoute] int id,
        [FromBody] SetPackagingPriceRequest request, CancellationToken ct = default)
        => SendAsync(new SetPackagingPriceCommand(productId, id, request.Price, request.CompanyId), ct);

    [HttpDelete("packagings/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Delete([FromRoute] int productId, [FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new DeletePackagingCommand(productId, id), ct);
}
