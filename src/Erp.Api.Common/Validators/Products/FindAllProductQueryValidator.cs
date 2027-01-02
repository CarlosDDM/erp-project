using FluentValidation;
using Erp.Application.Queries.Products.FindAllProduct;
namespace Erp.Api.Common.Validators.Products;

public class FindAllProductQueryValidator : PagedQueryValidator<FindAllProductQuery>
{
    public FindAllProductQueryValidator()
    {
        RuleFor(x => x.CompanyId)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");

        RuleFor(x => x.Search)
            .MaximumLength(100).WithMessage("A busca deve ter no máximo 100 caracteres.");
    }
}
