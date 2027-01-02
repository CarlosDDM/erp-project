using FluentValidation;
using Erp.Application.Commands.Suppliers.DisableSupplier;

namespace Erp.Api.Common.Validators.Suppliers;

public sealed class DisableSupplierCommandValidator : AbstractValidator<DisableSupplierCommand>
{
    public DisableSupplierCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id do fornecedor não pode ser zerado ou negativo.");
    }
}
