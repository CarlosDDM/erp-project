using FluentValidation;
using Erp.Application.Commands.Companies.CreateCompany;

namespace Erp.Api.Common.Validators.Companies;

public sealed class CreateCompanyCommandValidator : AbstractValidator<CreateCompanyCommand>
{
    public CreateCompanyCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("O nome não pode ser vazio.")
            .MaximumLength(100).WithMessage("O nome deve ter no máximo 100 caracteres.");

        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Tipo de empresa inválido.");

        RuleFor(x => x.ParentCompanyId)
            .GreaterThan(0).WithMessage("O Id da matriz não pode ser zerado ou negativo.");
    }
}
