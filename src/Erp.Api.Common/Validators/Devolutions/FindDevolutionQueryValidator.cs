using FluentValidation;
using Erp.Application.Queries.Devolutions.FindDevolution;

namespace Erp.Api.Common.Validators.Devolutions;

public sealed class FindDevolutionQueryValidator : AbstractValidator<FindDevolutionQuery>
{
    public FindDevolutionQueryValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id da devolução não pode ser zerado ou negativo.");
    }
}
