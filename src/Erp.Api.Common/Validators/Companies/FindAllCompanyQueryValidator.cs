using FluentValidation;
using Erp.Application.Queries.Companies.FindAllCompany;

namespace Erp.Api.Common.Validators.Companies;

public sealed class FindAllCompanyQueryValidator : PagedQueryValidator<FindAllCompanyQuery>
{
    public FindAllCompanyQueryValidator()
    {
        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Tipo de empresa inválido.");

        RuleFor(x => x.ParentCompanyId)
            .GreaterThan(0).WithMessage("O Id da matriz não pode ser zerado ou negativo.");
    }
}
