using FluentValidation;
using Erp.Application.Commands.StockTransfers.CancelStockTransfer;

namespace Erp.Api.Common.Validators.StockTransfers;

public sealed class CancelStockTransferCommandValidator : AbstractValidator<CancelStockTransferCommand>
{
    public CancelStockTransferCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id da transferência não pode ser zerado ou negativo.");
    }
}
