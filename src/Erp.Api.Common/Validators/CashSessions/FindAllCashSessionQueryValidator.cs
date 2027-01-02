using FluentValidation;
using Erp.Application.Queries.CashSessions.FindAllCashSession;

namespace Erp.Api.Common.Validators.CashSessions;

public sealed class FindAllCashSessionQueryValidator : PagedQueryValidator<FindAllCashSessionQuery>
{
    public FindAllCashSessionQueryValidator()
    {
        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("Status inválido.");

        RuleFor(x => x.To)
            .GreaterThanOrEqualTo(x => x.From)
            .When(x => x.From is not null && x.To is not null)
            .WithMessage("A data final não pode ser anterior à inicial.");
    }
}
