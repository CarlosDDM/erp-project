using FluentValidation;
using Erp.Application.Queries.Suppliers.FindSupplier;

namespace Erp.Api.Common.Validators.Suppliers;

public sealed class FindSupplierQueryValidator : AbstractValidator<FindSupplierQuery>
{
    public FindSupplierQueryValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id do fornecedor não pode ser zerado ou negativo.");
    }
}
