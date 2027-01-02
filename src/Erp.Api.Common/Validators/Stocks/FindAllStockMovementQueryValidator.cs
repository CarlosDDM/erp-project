using FluentValidation;
using Erp.Application.Queries.Stocks.FindAllStockMovement;

namespace Erp.Api.Common.Validators.Stocks;

public sealed class FindAllStockMovementQueryValidator : PagedQueryValidator<FindAllStockMovementQuery>
{
    public FindAllStockMovementQueryValidator()
    {
        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Tipo de movimentação inválido.");

        RuleFor(x => x.To)
            .GreaterThanOrEqualTo(x => x.From)
            .When(x => x.From is not null && x.To is not null)
            .WithMessage("A data final não pode ser anterior à inicial.");
    }
}
