using FluentValidation;
using Erp.Application.Commands.Users.RemoveUserCompany;

namespace Erp.Api.Common.Validators.Users;

public sealed class RemoveUserCompanyCommandValidator : AbstractValidator<RemoveUserCompanyCommand>
{
    public RemoveUserCompanyCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id do usuário não pode ser zerado ou negativo.");

        RuleFor(x => x.CompanyId)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");
    }
}
