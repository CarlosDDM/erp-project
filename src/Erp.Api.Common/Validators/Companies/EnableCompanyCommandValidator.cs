using FluentValidation;
using Erp.Application.Commands.Companies.EnableCompany;

namespace Erp.Api.Common.Validators.Companies;

public sealed class EnableCompanyCommandValidator : AbstractValidator<EnableCompanyCommand>
{
    public EnableCompanyCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");
    }
}
