using FluentValidation;
using Erp.Application.Commands.Orders.CreateOrder;

namespace Erp.Api.Common.Validators.Orders;

public sealed class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.CompanyId)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");

        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("O Id do usuário não pode ser zerado ou negativo.");

        RuleForEach(x => x.Items)
            .NotNull().WithMessage("Item inválido.")
            .SetValidator(new OrderItemRequestValidator());
    }
}
