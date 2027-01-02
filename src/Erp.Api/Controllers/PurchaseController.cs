using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Controllers;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Purchases.FindAllPurchase;
using Erp.Application.Queries.Purchases.FindPurchase;

namespace Erp.Api.Controllers;

/// <summary>As compras gravadas. Quem as cria é a conclusão de uma entrada de mercadoria.</summary>
public sealed class PurchaseController : ApiControllerBase
{
    public PurchaseController(IMediator mediator) : base(mediator)
    {
    }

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
                To = request.To,
                WithoutReceipt = request.WithoutReceipt
            },
            ct);
}
