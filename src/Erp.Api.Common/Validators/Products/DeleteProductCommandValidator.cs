using FluentValidation;
using Erp.Application.Commands.Products.DeleteProduct;

namespace Erp.Api.Common.Validators.Products;

public class DeleteProductCommandValidator : AbstractValidator<DeleteProductCommand>
{
    public DeleteProductCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("O Id do produto é obrigatório.")
            .GreaterThan(0).WithMessage("O Id do produto não pode ser zerado ou negativo.");
    }
}
