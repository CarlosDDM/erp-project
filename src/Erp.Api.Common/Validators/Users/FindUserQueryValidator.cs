using FluentValidation;
using Erp.Application.Queries.Users.FindUser;

namespace Erp.Api.Common.Validators.Users;

public sealed class FindUserQueryValidator : AbstractValidator<FindUserQuery>
{
    public FindUserQueryValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id do usuário não pode ser zerado ou negativo.");
    }
}
