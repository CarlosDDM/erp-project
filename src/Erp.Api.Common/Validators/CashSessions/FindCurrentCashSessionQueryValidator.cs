using FluentValidation;
using Erp.Application.Queries.CashSessions.FindCurrentCashSession;

namespace Erp.Api.Common.Validators.CashSessions;

public sealed class FindCurrentCashSessionQueryValidator : AbstractValidator<FindCurrentCashSessionQuery>
{
    public FindCurrentCashSessionQueryValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("O Id do usuário não pode ser zerado ou negativo.");
    }
}
