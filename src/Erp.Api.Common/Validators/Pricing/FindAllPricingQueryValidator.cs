using FluentValidation;
using Erp.Application.Queries.Pricing.FindAllPricing;

namespace Erp.Api.Common.Validators.Pricing;

public sealed class FindAllPricingQueryValidator : PagedQueryValidator<FindAllPricingQuery>
{
    public FindAllPricingQueryValidator()
    {
        RuleFor(x => x.CompanyId)
            .GreaterThan(0).WithMessage("Informe a empresa: o custo é calculado por loja.");

        RuleFor(x => x.Search)
            .MaximumLength(100).WithMessage("A busca deve ter no máximo 100 caracteres.");
    }
}
