using FluentValidation;
using Erp.Application.Queries.Companies.FindCompany;

namespace Erp.Api.Common.Validators.Companies;

public sealed class FindCompanyQueryValidator : AbstractValidator<FindCompanyQuery>
{
    public FindCompanyQueryValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");
    }
}
