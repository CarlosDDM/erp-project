using FluentValidation;
using Erp.Application.Commands.Orders.AddOrderItem;

namespace Erp.Api.Common.Validators.Orders;

public sealed class AddOrderItemCommandValidator : AbstractValidator<AddOrderItemCommand>
{
    public AddOrderItemCommandValidator()
    {
        RuleFor(x => x.OrderId)
            .GreaterThan(0).WithMessage("O Id do pedido não pode ser zerado ou negativo.");

        RuleFor(x => x.Item)
            .NotNull().WithMessage("Item inválido.")
            .SetValidator(new OrderItemRequestValidator());
    }
}
