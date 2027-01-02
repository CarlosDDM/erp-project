using FluentValidation;
using Erp.Application.Commands.Users.ChangeUserPassword;

namespace Erp.Api.Common.Validators.Users;

public sealed class ChangeUserPasswordCommandValidator : AbstractValidator<ChangeUserPasswordCommand>
{
    public ChangeUserPasswordCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id do usuário não pode ser zerado ou negativo.");

        RuleFor(x => x.NewPassword)
            .NotNull().WithMessage("A senha é obrigatória.")
            .Length(8, 128).WithMessage("A senha deve ter entre 8 e 128 caracteres.");
    }
}
