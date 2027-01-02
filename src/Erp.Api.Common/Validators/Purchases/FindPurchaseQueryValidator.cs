using FluentValidation;
using Erp.Application.Queries.Purchases.FindPurchase;

namespace Erp.Api.Common.Validators.Purchases;

public sealed class FindPurchaseQueryValidator : AbstractValidator<FindPurchaseQuery>
{
    public FindPurchaseQueryValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id da compra não pode ser zerado ou negativo.");
    }
}
