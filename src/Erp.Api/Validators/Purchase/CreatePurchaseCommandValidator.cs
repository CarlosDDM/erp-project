using FluentValidation;
using Erp.Application.Commands.Purchases.CreatePurchase;

namespace Erp.Api.Validators.Purchase;

public sealed class CreatePurchaseCommandValidator : AbstractValidator<CreatePurchaseCommand>
{
    public CreatePurchaseCommandValidator()
    {
        RuleFor(x => x.CompanyId)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");

        RuleFor(x => x.SupplierId)
            .GreaterThan(0).WithMessage("O Id do fornecedor não pode ser zerado ou negativo.");

        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("O Id do usuário não pode ser zerado ou negativo.");

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("A compra deve ter pelo menos um item.")
            .Must(items => items is null || items.Where(i => i is not null).GroupBy(i => i.ProductId).All(g => g.Count() == 1))
            .WithMessage("O mesmo produto não pode se repetir na compra.");

        RuleForEach(x => x.Items)
            .NotNull().WithMessage("Item inválido.")
            .ChildRules(item =>
            {
                item.RuleFor(i => i.ProductId)
                    .GreaterThan(0).WithMessage("O Id do produto não pode ser zerado ou negativo.");

                item.RuleFor(i => i.Quantity)
                    .GreaterThan(0).WithMessage("A quantidade não pode ser menor ou igual a 0.")
                    .LessThanOrEqualTo(999_999_999m).WithMessage("A quantidade está fora do limite permitido.")
                    .Must(q => decimal.Round(q, 3) == q).WithMessage("A quantidade deve ter no máximo 3 casas decimais.");

                item.RuleFor(i => i.UnitPrice)
                    .GreaterThan(0).WithMessage("O preço não pode ser menor ou igual a 0.")
                    .LessThanOrEqualTo(999_999_999m).WithMessage("O preço está fora do limite permitido.")
                    .Must(p => decimal.Round(p, 2) == p).WithMessage("O preço deve ter no máximo 2 casas decimais.");
            });
    }
}
