using FluentValidation;
using Erp.Application.Queries.Users.FindAllUser;

namespace Erp.Api.Common.Validators.Users;

public sealed class FindAllUserQueryValidator : PagedQueryValidator<FindAllUserQuery>
{
    public FindAllUserQueryValidator()
    {
        RuleFor(x => x.CompanyId)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");
    }
}
