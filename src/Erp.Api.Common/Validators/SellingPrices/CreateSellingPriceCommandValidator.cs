using FluentValidation;
using Erp.Application.Commands.SellingPrices.CreateSellingPrice;

namespace Erp.Api.Common.Validators.SellingPrices;

public sealed class CreateSellingPriceCommandValidator : AbstractValidator<CreateSellingPriceCommand>
{
    public CreateSellingPriceCommandValidator()
    {
        RuleFor(x => x.Price)
            .GreaterThan(0)
            .WithMessage("O preço deve ser maior que zero.")
            .PrecisionScale(10, 2, ignoreTrailingZeros: true)
            .WithMessage("O preço deve ter no máximo 2 casas decimais.");

        RuleFor(x => x.ProductId)
            .NotEmpty().WithMessage("O Id do produto não pode ser vazio.")
            .GreaterThan(0).WithMessage("O Id do produto não pode ser zerado ou negativo.");

        RuleFor(x => x.CompanyId)
            .GreaterThan(0)
            .When(x => x.CompanyId.HasValue)
            .WithMessage("O Id da empresa não pode ser zerado ou negativo.");
    }
}
