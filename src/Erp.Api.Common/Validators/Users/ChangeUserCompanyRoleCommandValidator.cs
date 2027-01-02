using FluentValidation;
using Erp.Application.Commands.Users.ChangeUserCompanyRole;

namespace Erp.Api.Common.Validators.Users;

public sealed class ChangeUserCompanyRoleCommandValidator : AbstractValidator<ChangeUserCompanyRoleCommand>
{
    public ChangeUserCompanyRoleCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("O Id do usuário não pode ser zerado ou negativo.");

        RuleFor(x => x.CompanyId)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");

        RuleFor(x => x.RoleId)
            .GreaterThan(0).WithMessage("O Id do perfil não pode ser zerado ou negativo.");
    }
}
