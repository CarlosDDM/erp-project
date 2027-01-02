using FluentValidation;
using Erp.Application.Commands.StockTransfers.SendStockTransfer;

namespace Erp.Api.Common.Validators.StockTransfers;

public sealed class SendStockTransferCommandValidator : AbstractValidator<SendStockTransferCommand>
{
    public SendStockTransferCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id da transferência não pode ser zerado ou negativo.");

        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("O Id do usuário não pode ser zerado ou negativo.");
    }
}
