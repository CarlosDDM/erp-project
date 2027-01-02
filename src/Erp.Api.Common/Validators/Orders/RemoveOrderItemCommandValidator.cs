using FluentValidation;
using Erp.Application.Commands.Orders.RemoveOrderItem;

namespace Erp.Api.Common.Validators.Orders;

public sealed class RemoveOrderItemCommandValidator : AbstractValidator<RemoveOrderItemCommand>
{
    public RemoveOrderItemCommandValidator()
    {
        RuleFor(x => x.OrderId)
            .GreaterThan(0).WithMessage("O Id do pedido não pode ser zerado ou negativo.");

        RuleFor(x => x.ProductId)
            .GreaterThan(0).WithMessage("O Id do produto não pode ser zerado ou negativo.");
    }
}
