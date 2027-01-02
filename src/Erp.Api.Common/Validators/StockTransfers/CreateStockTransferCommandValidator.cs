using FluentValidation;
using Erp.Application.Commands.StockTransfers.CreateStockTransfer;

namespace Erp.Api.Common.Validators.StockTransfers;

public sealed class CreateStockTransferCommandValidator : AbstractValidator<CreateStockTransferCommand>
{
    public CreateStockTransferCommandValidator()
    {
        RuleFor(x => x.FromCompanyId)
            .GreaterThan(0).WithMessage("O Id da empresa de origem não pode ser zerado ou negativo.");

        RuleFor(x => x.ToCompanyId)
            .GreaterThan(0).WithMessage("O Id da empresa de destino não pode ser zerado ou negativo.")
            .NotEqual(x => x.FromCompanyId).WithMessage("A empresa de origem e a de destino devem ser diferentes.");

        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("O Id do usuário não pode ser zerado ou negativo.");

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("A transferência deve ter pelo menos um item.");

        RuleForEach(x => x.Items)
            .NotNull().WithMessage("Item inválido.")
            .ChildRules(item =>
            {
                item.RuleFor(i => i.ProductId)
                    .GreaterThan(0).WithMessage("O Id do produto não pode ser zerado ou negativo.");

                item.RuleFor(i => i.Quantity)
                    .GreaterThan(0).WithMessage("A quantidade não pode ser menor ou igual a 0.")
                    .LessThanOrEqualTo(999_999_999m).WithMessage("A quantidade está fora do limite permitido.");
            });
    }
}
