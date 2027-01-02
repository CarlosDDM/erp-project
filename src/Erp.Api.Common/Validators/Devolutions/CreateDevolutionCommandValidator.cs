using FluentValidation;
using Erp.Application.Commands.Devolutions.CreateDevolution;

namespace Erp.Api.Common.Validators.Devolutions;

public sealed class CreateDevolutionCommandValidator : AbstractValidator<CreateDevolutionCommand>
{
    public CreateDevolutionCommandValidator()
    {
        RuleFor(x => x.OrderId)
            .GreaterThan(0).WithMessage("O Id do pedido não pode ser zerado ou negativo.");

        RuleFor(x => x.CompanyId)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");

        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("O Id do usuário não pode ser zerado ou negativo.");

        RuleFor(x => x.Reason)
            .MaximumLength(500).WithMessage("O motivo deve ter no máximo 500 caracteres.");

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("A devolução deve ter pelo menos um item.");

        RuleForEach(x => x.Items)
            .NotNull().WithMessage("Item inválido.")
            .ChildRules(item =>
            {
                item.RuleFor(i => i.OrderItemId)
                    .GreaterThan(0).WithMessage("O Id do item do pedido não pode ser zerado ou negativo.");

                item.RuleFor(i => i.Quantity)
                    .GreaterThan(0).WithMessage("A quantidade não pode ser menor ou igual a 0.")
                    .Must(q => decimal.Round(q, 3) == q).WithMessage("A quantidade deve ter no máximo 3 casas decimais.");
            });
    }
}
