using FluentValidation;
using Erp.Application.Queries.Suppliers.FindAllSupplier;

namespace Erp.Api.Common.Validators.Suppliers;

public sealed class FindAllSupplierQueryValidator : PagedQueryValidator<FindAllSupplierQuery>
{
    public FindAllSupplierQueryValidator()
    {
        RuleFor(x => x.Search)
            .MaximumLength(100).WithMessage("A busca deve ter no máximo 100 caracteres.");
    }
}
