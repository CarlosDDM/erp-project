using FluentValidation;
using Erp.Application.Commands.Roles.UpdateRole;

namespace Erp.Api.Common.Validators.Roles;

public sealed class UpdateRoleCommandValidator : AbstractValidator<UpdateRoleCommand>
{
    public UpdateRoleCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id do perfil não pode ser zerado ou negativo.");

        RuleFor(x => x.Type)
            .NotEmpty().WithMessage("O nome do perfil não pode ser vazio.");
    }
}
