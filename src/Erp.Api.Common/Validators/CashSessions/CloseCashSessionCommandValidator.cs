using FluentValidation;
using Erp.Application.Commands.CashSessions.CloseCashSession;

namespace Erp.Api.Common.Validators.CashSessions;

public sealed class CloseCashSessionCommandValidator : AbstractValidator<CloseCashSessionCommand>
{
    public CloseCashSessionCommandValidator()
    {
        RuleFor(x => x.CashSessionId)
            .GreaterThan(0).WithMessage("O Id do caixa não pode ser zerado ou negativo.");

        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("O Id do usuário não pode ser zerado ou negativo.");

        RuleFor(x => x.Counted)
            .NotNull().WithMessage("Informe os valores contados.");

        RuleForEach(x => x.Counted)
            .NotNull().WithMessage("Valor contado inválido.")
            .ChildRules(count =>
            {
                count.RuleFor(c => c.Method)
                    .IsInEnum().WithMessage("Forma de pagamento inválida.");

                count.RuleFor(c => c.Amount)
                    .GreaterThanOrEqualTo(0).WithMessage("O valor contado não pode ser negativo.")
                    .Must(a => decimal.Round(a, 2) == a).WithMessage("O valor contado deve ter no máximo 2 casas decimais.");
            });

        RuleFor(x => x.Note)
            .MaximumLength(500).WithMessage("A observação deve ter no máximo 500 caracteres.");
    }
}
