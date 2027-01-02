using FluentValidation;
using Erp.Application.Commands.Orders.CheckoutOrder;

namespace Erp.Api.Common.Validators.Orders;

public sealed class CheckoutOrderCommandValidator : AbstractValidator<CheckoutOrderCommand>
{
    public CheckoutOrderCommandValidator()
    {
        RuleFor(x => x.OrderId)
            .GreaterThan(0).WithMessage("O Id do pedido não pode ser zerado ou negativo.");

        RuleFor(x => x.Payments)
            .NotEmpty().WithMessage("Informe pelo menos um pagamento.");

        RuleForEach(x => x.Payments)
            .NotNull().WithMessage("Pagamento inválido.")
            .ChildRules(payment =>
            {
                payment.RuleFor(p => p.Method)
                    .IsInEnum().WithMessage("Forma de pagamento inválida.");

                payment.RuleFor(p => p.Amount)
                    .GreaterThan(0).WithMessage("O valor do pagamento deve ser maior que zero.")
                    .Must(a => decimal.Round(a, 2) == a).WithMessage("O valor do pagamento deve ter no máximo 2 casas decimais.");
            });
    }
}
