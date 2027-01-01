using FluentValidation;
using Erp.Application.Queries.CashSessions.FindCashSession;

namespace Erp.Api.Validators.CashSession;

public sealed class FindCashSessionQueryValidator : AbstractValidator<FindCashSessionQuery>
{
    public FindCashSessionQueryValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id do caixa não pode ser zerado ou negativo.");
    }
}
