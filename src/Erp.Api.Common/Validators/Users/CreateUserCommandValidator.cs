using FluentValidation;
using Erp.Application.Commands.Users.CreateUser;

namespace Erp.Api.Common.Validators.Users;

public sealed class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("O nome não pode ser vazio.")
            .MaximumLength(60).WithMessage("O nome deve ter no máximo 60 caracteres.");

        RuleFor(x => x.Login)
            .NotEmpty().WithMessage("O login não pode ser vazio.");

        RuleFor(x => x.Password)
            .NotNull().WithMessage("A senha é obrigatória.")
            .Length(8, 128).WithMessage("A senha deve ter entre 8 e 128 caracteres.");

        RuleFor(x => x.Companies)
            .NotEmpty().WithMessage("Informe pelo menos uma empresa para o usuário.")
            .Must(companies => companies is null
                || companies.Where(c => c is not null).GroupBy(c => c.CompanyId).All(g => g.Count() == 1))
            .WithMessage("A mesma empresa foi informada mais de uma vez.");

        RuleForEach(x => x.Companies)
            .NotNull().WithMessage("Vínculo de empresa inválido.")
            .ChildRules(company =>
            {
                company.RuleFor(c => c.CompanyId)
                    .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");
                company.RuleFor(c => c.RoleId)
                    .GreaterThan(0).WithMessage("O Id do perfil não pode ser zerado ou negativo.");
            });
    }
}
