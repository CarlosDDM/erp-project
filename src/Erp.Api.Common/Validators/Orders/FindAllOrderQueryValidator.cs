using FluentValidation;
using Erp.Application.Queries.Orders.FindAllOrder;

namespace Erp.Api.Common.Validators.Orders;

public sealed class FindAllOrderQueryValidator : PagedQueryValidator<FindAllOrderQuery>
{
    public FindAllOrderQueryValidator()
    {
        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("Status inválido.");

        RuleFor(x => x.To)
            .GreaterThanOrEqualTo(x => x.From)
            .When(x => x.From is not null && x.To is not null)
            .WithMessage("A data final não pode ser anterior à inicial.");
    }
}
