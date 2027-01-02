using FluentValidation;
using Erp.Application.Commands.Suppliers.CreateSupplier;

namespace Erp.Api.Common.Validators.Suppliers;

public sealed class CreateSupplierCommandValidator : AbstractValidator<CreateSupplierCommand>
{
    public CreateSupplierCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("O nome não pode ser vazio.")
            .MaximumLength(100).WithMessage("O nome deve ter no máximo 100 caracteres.");

        RuleFor(x => x.Cnpj)
            .NotEmpty().WithMessage("O CNPJ é obrigatório.");

        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("O telefone não pode ser vazio.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("O e-mail não pode ser vazio.");
    }
}
