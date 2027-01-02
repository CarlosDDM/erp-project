using FluentValidation;
using Erp.Application.Queries.Stocks.FindAllStock;

namespace Erp.Api.Common.Validators.Stocks;

public sealed class FindAllStockQueryValidator : PagedQueryValidator<FindAllStockQuery>
{
    public FindAllStockQueryValidator()
    {
        RuleFor(x => x.Search)
            .MaximumLength(100).WithMessage("A busca deve ter no máximo 100 caracteres.");
    }
}
