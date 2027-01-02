using FluentValidation;
using Erp.Application.DTOs.Requests;

namespace Erp.Api.Common.Validators.Orders;

public sealed class OrderItemRequestValidator : AbstractValidator<OrderItemRequest>
{
    public OrderItemRequestValidator()
    {
        RuleFor(x => x)
            .Must(x => (x.ProductId is null) != string.IsNullOrWhiteSpace(x.Barcode))
            .WithMessage("Informe o Id do produto ou o código de barras, apenas um deles.");

        RuleFor(x => x.ProductId)
            .GreaterThan(0).WithMessage("O Id do produto não pode ser zerado ou negativo.");

        RuleFor(x => x.PackagingId)
            .GreaterThan(0).WithMessage("O Id da embalagem não pode ser zerado ou negativo.");

        RuleFor(x => x)
            .Must(x => x.PackagingId is null || x.ProductId is not null)
            .WithMessage("Informe o Id do produto junto com o da embalagem.");

        RuleFor(x => x.Barcode)
            .MaximumLength(20).WithMessage("O código de barras deve ter no máximo 20 caracteres.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("A quantidade não pode ser menor ou igual a 0.")
            .LessThanOrEqualTo(999_999_999m).WithMessage("A quantidade está fora do limite permitido.")
            .Must(q => decimal.Round(q, 3) == q).WithMessage("A quantidade deve ter no máximo 3 casas decimais.");

        RuleFor(x => x.Discount)
            .GreaterThanOrEqualTo(0).WithMessage("O desconto não pode ser negativo.")
            .Must(d => decimal.Round(d, 2) == d).WithMessage("O desconto deve ter no máximo 2 casas decimais.");
    }
}
