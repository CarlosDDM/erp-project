using FluentValidation;
using Erp.Application.Queries.Suppliers.FindSupplier;

namespace Erp.Api.Validators.Supplier;

public sealed class FindSupplierQueryValidator : AbstractValidator<FindSupplierQuery>
{
    public FindSupplierQueryValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id do fornecedor não pode ser zerado ou negativo.");
    }
}
