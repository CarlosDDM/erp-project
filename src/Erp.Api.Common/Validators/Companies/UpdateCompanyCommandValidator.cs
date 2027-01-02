using FluentValidation;
using Erp.Application.Commands.Companies.UpdateCompany;

namespace Erp.Api.Common.Validators.Companies;

public sealed class UpdateCompanyCommandValidator : AbstractValidator<UpdateCompanyCommand>
{
    public UpdateCompanyCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("O nome não pode ser vazio.")
            .MaximumLength(100).WithMessage("O nome deve ter no máximo 100 caracteres.");

        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Tipo de empresa inválido.");

        RuleFor(x => x.ParentCompanyId)
            .GreaterThan(0).WithMessage("O Id da matriz não pode ser zerado ou negativo.");
    }
}
