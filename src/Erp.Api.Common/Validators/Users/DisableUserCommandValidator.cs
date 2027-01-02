using FluentValidation;
using Erp.Application.Commands.Users.DisableUser;

namespace Erp.Api.Common.Validators.Users;

public sealed class DisableUserCommandValidator : AbstractValidator<DisableUserCommand>
{
    public DisableUserCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id do usuário não pode ser zerado ou negativo.");
    }
}
