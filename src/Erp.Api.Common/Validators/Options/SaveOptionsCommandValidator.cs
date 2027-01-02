using FluentValidation;
using Erp.Application.Commands.Options.SaveOptions;

namespace Erp.Api.Common.Validators.Options;

public sealed class SaveOptionsCommandValidator : AbstractValidator<SaveOptionsCommand>
{
    public SaveOptionsCommandValidator()
    {
        RuleFor(x => x.CompanyId)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");
    }
}
