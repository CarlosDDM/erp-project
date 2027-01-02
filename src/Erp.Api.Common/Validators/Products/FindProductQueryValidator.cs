using FluentValidation;
using Erp.Application.Queries.Products.FindProduct;

namespace Erp.Api.Common.Validators.Products;

public class FindProductQueryValidator : AbstractValidator<FindProductQuery>
{
    public FindProductQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("O Id do produto é obrigatório.")
            .GreaterThan(0).WithMessage("O Id do produto é obrigatório e não pode ser zerado ou negativo.");
        RuleFor(x => x.CompanyId)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");
    }
}
