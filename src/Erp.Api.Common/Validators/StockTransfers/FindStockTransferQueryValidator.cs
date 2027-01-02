using FluentValidation;
using Erp.Application.Queries.StockTransfers.FindStockTransfer;

namespace Erp.Api.Common.Validators.StockTransfers;

public sealed class FindStockTransferQueryValidator : AbstractValidator<FindStockTransferQuery>
{
    public FindStockTransferQueryValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("O Id da transferência não pode ser zerado ou negativo.");
    }
}
