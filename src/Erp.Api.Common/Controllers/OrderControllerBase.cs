using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Responses;
using Erp.Application.Commands.Orders.CancelOrder;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Orders.FindAllOrder;
using Erp.Application.Queries.Orders.FindOrder;

namespace Erp.Api.Common.Controllers;

/// <summary>Consulta e cancelamento de vendas, que o PDV e o Gerencial fazem.</summary>
public abstract class OrderControllerBase : ApiControllerBase
{
    protected OrderControllerBase(IMediator mediator) : base(mediator)
    {
    }

    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Cancel([FromRoute] int id, [FromBody] CancelOrderRequest request, CancellationToken ct = default)
        => SendAsync(new CancelOrderCommand(id, request.UserId, request.Reason), ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetById([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new FindOrderQuery(id), ct);

    [HttpGet]
    [ProducesResponseType<OrderListResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetAll([FromQuery] FindAllOrderRequest request, CancellationToken ct = default)
        => SendAsync(
            new FindAllOrderQuery
            {
                Page = request.Page,
                PageSize = request.PageSize,
                CompanyId = request.CompanyId,
                UserId = request.UserId,
                Status = request.Status,
                From = request.From,
                To = request.To,
                PaymentMethod = request.PaymentMethod
            },
            ct);
}
