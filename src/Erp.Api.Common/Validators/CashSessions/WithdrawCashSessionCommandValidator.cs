using FluentValidation;
using Erp.Application.Commands.CashSessions.WithdrawCashSession;

namespace Erp.Api.Common.Validators.CashSessions;

public sealed class WithdrawCashSessionCommandValidator : AbstractValidator<WithdrawCashSessionCommand>
{
    public WithdrawCashSessionCommandValidator()
    {
        RuleFor(x => x.CashSessionId)
            .GreaterThan(0).WithMessage("O Id do caixa não pode ser zerado ou negativo.")
            .When(x => x.CompanyId is null);

        RuleFor(x => x.CompanyId)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");

        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("O Id do usuário não pode ser zerado ou negativo.");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("O valor deve ser maior que zero.")
            .Must(a => decimal.Round(a, 2) == a).WithMessage("O valor deve ter no máximo 2 casas decimais.");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("O motivo é obrigatório.")
            .MaximumLength(500).WithMessage("O motivo deve ter no máximo 500 caracteres.");
    }
}
