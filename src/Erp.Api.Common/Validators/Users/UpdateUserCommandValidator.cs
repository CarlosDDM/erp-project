using FluentValidation;
using Erp.Application.Commands.Users.UpdateUser;

namespace Erp.Api.Common.Validators.Users;

public sealed class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id do usuário não pode ser zerado ou negativo.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("O nome não pode ser vazio.")
            .MaximumLength(60).WithMessage("O nome deve ter no máximo 60 caracteres.");

        RuleFor(x => x.Login)
            .NotEmpty().WithMessage("O login não pode ser vazio.");
    }
}
