using FluentValidation;
using Erp.Application.Queries.CashSessions.FindCashSession;

namespace Erp.Api.Common.Validators.CashSessions;

public sealed class FindCashSessionQueryValidator : AbstractValidator<FindCashSessionQuery>
{
    public FindCashSessionQueryValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id do caixa não pode ser zerado ou negativo.");
    }
}
