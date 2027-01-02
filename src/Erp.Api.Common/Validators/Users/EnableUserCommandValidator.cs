using FluentValidation;
using Erp.Application.Commands.Users.EnableUser;

namespace Erp.Api.Common.Validators.Users;

public sealed class EnableUserCommandValidator : AbstractValidator<EnableUserCommand>
{
    public EnableUserCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id do usuário não pode ser zerado ou negativo.");
    }
}
