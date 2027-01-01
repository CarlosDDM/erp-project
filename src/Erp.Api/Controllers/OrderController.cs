using MediatR;

namespace Erp.Api.Controllers;

public sealed class OrderController : OrderControllerBase
{
    public OrderController(IMediator mediator) : base(mediator)
    {
    }
}
