using FluentValidation;
using Erp.Application.Queries.Purchases.FindAllPurchase;

namespace Erp.Api.Common.Validators.Purchases;

public sealed class FindAllPurchaseQueryValidator : PagedQueryValidator<FindAllPurchaseQuery>
{
    public FindAllPurchaseQueryValidator()
    {
        RuleFor(x => x.To)
            .GreaterThanOrEqualTo(x => x.From)
            .When(x => x.From is not null && x.To is not null)
            .WithMessage("A data final não pode ser anterior à inicial.");
    }
}
