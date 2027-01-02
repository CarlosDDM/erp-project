using FluentValidation;
using Erp.Application.Queries.Products.FindAllProduct;
namespace Erp.Api.Validators.Product;

public class FindAllProductPagedValidation : PagedQueryValidator<FindAllProductQuery>
{
    public FindAllProductPagedValidation()
    {
        RuleFor(x => x.CompanyId)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");

        RuleFor(x => x.Search)
            .MaximumLength(100).WithMessage("A busca deve ter no máximo 100 caracteres.");
    }
}
