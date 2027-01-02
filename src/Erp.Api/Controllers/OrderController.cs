using MediatR;
using Erp.Api.Common.Controllers;

namespace Erp.Api.Controllers;

public sealed class OrderController : OrderControllerBase
{
    public OrderController(IMediator mediator) : base(mediator)
    {
    }
}
