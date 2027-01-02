using FluentValidation;
using Erp.Application.Commands.CashSessions.OpenCashSession;

namespace Erp.Api.Common.Validators.CashSessions;

public sealed class OpenCashSessionCommandValidator : AbstractValidator<OpenCashSessionCommand>
{
    public OpenCashSessionCommandValidator()
    {
        RuleFor(x => x.CompanyId)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");

        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("O Id do usuário não pode ser zerado ou negativo.");

        RuleFor(x => x.OpeningAmount)
            .GreaterThanOrEqualTo(0).WithMessage("O valor de abertura não pode ser negativo.")
            .Must(a => decimal.Round(a, 2) == a).WithMessage("O valor deve ter no máximo 2 casas decimais.");
    }
}
