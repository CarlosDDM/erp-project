using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Controllers;
using Erp.Api.Common.Responses;
using Erp.Application.Commands.Orders.AddOrderItem;
using Erp.Application.Commands.Orders.CheckoutOrder;
using Erp.Application.Commands.Orders.CreateOrder;
using Erp.Application.Commands.Orders.RemoveOrderItem;
using Erp.Application.Commands.Orders.UpdateOrderItem;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;

namespace Erp.Pdv.Api.Controllers;

/// <summary>A venda no caixa: só o PDV monta e recebe.</summary>
public sealed class OrderController : OrderControllerBase
{
    public OrderController(IMediator mediator) : base(mediator)
    {
    }

    [HttpPost]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Create([FromBody] CreateOrderRequest request, CancellationToken ct = default)
        => SendAsync(
            new CreateOrderCommand(request.CompanyId, request.UserId, request.Items),
            ct,
            order => CreatedAtAction(nameof(GetById), new { id = order.Id }, order));

    [HttpPost("{id:int}/items")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> AddItem([FromRoute] int id, [FromBody] OrderItemRequest request, CancellationToken ct = default)
        => SendAsync(new AddOrderItemCommand(id, request), ct);

    [HttpPut("{id:int}/items/{productId:int}")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> UpdateItem([FromRoute] int id, [FromRoute] int productId,
        [FromBody] UpdateOrderItemRequest request, [FromQuery] int? packagingId = null, CancellationToken ct = default)
        => SendAsync(new UpdateOrderItemCommand(id, productId, request.Quantity, request.Discount, packagingId), ct);

    [HttpDelete("{id:int}/items/{productId:int}")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> RemoveItem([FromRoute] int id, [FromRoute] int productId, [FromQuery] int? packagingId = null,
        CancellationToken ct = default)
        => SendAsync(new RemoveOrderItemCommand(id, productId, packagingId), ct);

    [HttpPost("{id:int}/checkout")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Checkout([FromRoute] int id, [FromBody] CheckoutOrderRequest request, CancellationToken ct = default)
        => SendAsync(new CheckoutOrderCommand(id, request.Payments, request.ExpectedTotal), ct);
}
