using FluentValidation;
using Erp.Application.Commands.StockTransfers.ReceiveStockTransfer;

namespace Erp.Api.Common.Validators.StockTransfers;

public sealed class ReceiveStockTransferCommandValidator : AbstractValidator<ReceiveStockTransferCommand>
{
    public ReceiveStockTransferCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id da transferência não pode ser zerado ou negativo.");

        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("O Id do usuário não pode ser zerado ou negativo.");
    }
}
