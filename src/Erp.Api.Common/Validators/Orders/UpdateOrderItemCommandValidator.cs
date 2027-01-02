using FluentValidation;
using Erp.Application.Commands.Orders.UpdateOrderItem;

namespace Erp.Api.Common.Validators.Orders;

public sealed class UpdateOrderItemCommandValidator : AbstractValidator<UpdateOrderItemCommand>
{
    public UpdateOrderItemCommandValidator()
    {
        RuleFor(x => x.OrderId)
            .GreaterThan(0).WithMessage("O Id do pedido não pode ser zerado ou negativo.");

        RuleFor(x => x.ProductId)
            .GreaterThan(0).WithMessage("O Id do produto não pode ser zerado ou negativo.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("A quantidade não pode ser menor ou igual a 0.")
            .LessThanOrEqualTo(999_999_999m).WithMessage("A quantidade está fora do limite permitido.")
            .Must(q => decimal.Round(q, 3) == q).WithMessage("A quantidade deve ter no máximo 3 casas decimais.");

        RuleFor(x => x.Discount)
            .GreaterThanOrEqualTo(0).WithMessage("O desconto não pode ser negativo.")
            .Must(d => decimal.Round(d, 2) == d).WithMessage("O desconto deve ter no máximo 2 casas decimais.");
    }
}
