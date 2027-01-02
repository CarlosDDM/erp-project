using FluentValidation;
using Erp.Application.Queries.Devolutions.FindAllDevolution;

namespace Erp.Api.Common.Validators.Devolutions;

public sealed class FindAllDevolutionQueryValidator : PagedQueryValidator<FindAllDevolutionQuery>
{
    public FindAllDevolutionQueryValidator()
    {
        RuleFor(x => x.To)
            .GreaterThanOrEqualTo(x => x.From)
            .When(x => x.From is not null && x.To is not null)
            .WithMessage("A data final não pode ser anterior à inicial.");
    }
}
