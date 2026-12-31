using FluentValidation;
using Erp.Application.Commands.Stocks.AdjustStock;

namespace Erp.Api.Validators.Stock;

public sealed class AdjustStockCommandValidator : AbstractValidator<AdjustStockCommand>
{
    public AdjustStockCommandValidator()
    {
        RuleFor(x => x.CompanyId)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");

        RuleFor(x => x.ProductId)
            .GreaterThan(0).WithMessage("O Id do produto não pode ser zerado ou negativo.");

        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("O Id do usuário não pode ser zerado ou negativo.");

        RuleFor(x => x.Quantity)
            .NotEqual(0).WithMessage("A quantidade não pode ser zero.")
            .InclusiveBetween(-999_999_999m, 999_999_999m).WithMessage("A quantidade está fora do limite permitido.");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("O motivo é obrigatório.")
            .MaximumLength(500).WithMessage("O motivo não pode ter mais que 500 caracteres.");
    }
}
