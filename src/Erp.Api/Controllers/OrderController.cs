using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Responses;
using Erp.Application.Commands.Orders.AddOrderItem;
using Erp.Application.Commands.Orders.CancelOrder;
using Erp.Application.Commands.Orders.CheckoutOrder;
using Erp.Application.Commands.Orders.CreateOrder;
using Erp.Application.Commands.Orders.RemoveOrderItem;
using Erp.Application.Commands.Orders.UpdateOrderItem;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Orders.FindAllOrder;
using Erp.Application.Queries.Orders.FindOrder;

namespace Erp.Api.Controllers;

public sealed class OrderController : ApiControllerBase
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
        [FromBody] UpdateOrderItemRequest request, CancellationToken ct = default)
        => SendAsync(new UpdateOrderItemCommand(id, productId, request.Quantity, request.Discount), ct);

    [HttpDelete("{id:int}/items/{productId:int}")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> RemoveItem([FromRoute] int id, [FromRoute] int productId, CancellationToken ct = default)
        => SendAsync(new RemoveOrderItemCommand(id, productId), ct);

    [HttpPost("{id:int}/checkout")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Checkout([FromRoute] int id, [FromBody] CheckoutOrderRequest request, CancellationToken ct = default)
        => SendAsync(new CheckoutOrderCommand(id, request.Payments), ct);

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
