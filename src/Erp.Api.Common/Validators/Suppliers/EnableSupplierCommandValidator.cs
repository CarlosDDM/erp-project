using FluentValidation;
using Erp.Application.Commands.Suppliers.EnableSupplier;

namespace Erp.Api.Common.Validators.Suppliers;

public sealed class EnableSupplierCommandValidator : AbstractValidator<EnableSupplierCommand>
{
    public EnableSupplierCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id do fornecedor não pode ser zerado ou negativo.");
    }
}
