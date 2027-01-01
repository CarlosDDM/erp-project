using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Responses;
using Erp.Application.Commands.Purchases.CreatePurchase;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Purchases.FindAllPurchase;
using Erp.Application.Queries.Purchases.FindPurchase;

namespace Erp.Api.Controllers;

public sealed class PurchaseController : ApiControllerBase
{
    public PurchaseController(IMediator mediator) : base(mediator)
    {
    }

    // Sem Location: a compra gera várias linhas e não há um recurso único que as agrupe.
    [HttpPost]
    [ProducesResponseType<CreatedPurchaseResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Create([FromBody] CreatePurchaseRequest request, CancellationToken ct = default)
        => SendAsync(
            new CreatePurchaseCommand(request.CompanyId, request.SupplierId, request.UserId, request.Items),
            ct,
            purchase => StatusCode(StatusCodes.Status201Created, purchase));

    [HttpGet("{id:int}")]
    [ProducesResponseType<PurchaseResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetById([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new FindPurchaseQuery(id), ct);

    [HttpGet]
    [ProducesResponseType<PaginationResponse<PurchaseResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetAll([FromQuery] FindAllPurchaseRequest request, CancellationToken ct = default)
        => SendAsync(
            new FindAllPurchaseQuery
            {
                Page = request.Page,
                PageSize = request.PageSize,
                CompanyId = request.CompanyId,
                SupplierId = request.SupplierId,
                ProductId = request.ProductId,
                From = request.From,
                To = request.To
            },
            ct);
}
