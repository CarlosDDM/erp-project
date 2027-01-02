using FluentValidation;
using Erp.Application.Queries.StockTransfers.FindAllStockTransfer;

namespace Erp.Api.Common.Validators.StockTransfers;

public sealed class FindAllStockTransferQueryValidator : PagedQueryValidator<FindAllStockTransferQuery>
{
    public FindAllStockTransferQueryValidator()
    {
        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("Status inválido.");
    }
}
