using FluentValidation;
using Erp.Application.Commands.Companies.SetCompanyFiscalData;

namespace Erp.Api.Common.Validators.Companies;

public sealed class SetCompanyFiscalDataCommandValidator : AbstractValidator<SetCompanyFiscalDataCommand>
{
    public SetCompanyFiscalDataCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");

        RuleFor(x => x.LegalName)
            .NotEmpty().WithMessage("A razão social não pode ser vazia.")
            .MaximumLength(150).WithMessage("A razão social deve ter no máximo 150 caracteres.");

        RuleFor(x => x.TaxRegime)
            .IsInEnum().WithMessage("Regime tributário inválido.");

        RuleFor(x => x.Address)
            .NotNull().WithMessage("O endereço é obrigatório.");
    }
}
