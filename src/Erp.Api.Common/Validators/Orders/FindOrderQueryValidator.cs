using FluentValidation;
using Erp.Application.Queries.Orders.FindOrder;

namespace Erp.Api.Common.Validators.Orders;

public sealed class FindOrderQueryValidator : AbstractValidator<FindOrderQuery>
{
    public FindOrderQueryValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id do pedido não pode ser zerado ou negativo.");
    }
}
