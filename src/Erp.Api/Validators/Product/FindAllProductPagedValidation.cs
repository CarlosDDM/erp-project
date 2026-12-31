using FluentValidation;
using Erp.Application.Queries.FindAllProduct;
namespace Erp.Api.Validators.Product;

public class FindAllProductPagedValidation : PagedQueryValidator<FindAllProductQuery>
{
    public FindAllProductPagedValidation()
    {
        RuleFor(x => x.CompanyId)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");
    }
}
