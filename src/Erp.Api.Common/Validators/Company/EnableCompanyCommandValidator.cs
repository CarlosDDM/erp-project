using FluentValidation;
using Erp.Application.Commands.Companies.EnableCompany;

namespace Erp.Api.Validators.Company;

public sealed class EnableCompanyCommandValidator : AbstractValidator<EnableCompanyCommand>
{
    public EnableCompanyCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");
    }
}
