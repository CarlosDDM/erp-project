using FluentValidation;
using Erp.Application.Commands.Roles.CreateRole;

namespace Erp.Api.Common.Validators.Roles;

public sealed class CreateRoleCommandValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleCommandValidator()
    {
        // O limite de tamanho é do domínio, que mede o valor sem espaços nas pontas.
        RuleFor(x => x.Type)
            .NotEmpty().WithMessage("O nome do perfil não pode ser vazio.");
    }
}
