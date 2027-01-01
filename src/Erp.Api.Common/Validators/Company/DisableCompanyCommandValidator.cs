using FluentValidation;
using Erp.Application.Commands.Companies.DisableCompany;

namespace Erp.Api.Validators.Company;

public sealed class DisableCompanyCommandValidator : AbstractValidator<DisableCompanyCommand>
{
    public DisableCompanyCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");
    }
}
