using FluentValidation;
using Erp.Application.Commands.Devolutions.CancelDevolution;

namespace Erp.Api.Common.Validators.Devolutions;

public sealed class CancelDevolutionCommandValidator : AbstractValidator<CancelDevolutionCommand>
{
    public CancelDevolutionCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id da devolução não pode ser zerado ou negativo.");

        RuleFor(x => x.ItemIds)
            .NotEmpty().When(x => x.ItemIds is not null)
            .WithMessage("Informe pelo menos um item ou omita a lista para incluir todos os pendentes.");

        RuleForEach(x => x.ItemIds)
            .GreaterThan(0).WithMessage("O Id do item não pode ser zerado ou negativo.");
    }
}
