using MediatR;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Products.Packagings.SetSaleMultiple;

public sealed class SetSaleMultipleHandler(IProductRepository products, IUnitOfWork unitOfWork)
    : IRequestHandler<SetSaleMultipleCommand, Result>
{
    public async Task<Result> Handle(SetSaleMultipleCommand command, CancellationToken ct)
    {
        var product = await products.FindProductAsync(command.ProductId, ct);

        if (product.IsFailure)
            return Result.Fail(product.Error, product.ErrorType);

        var set = product.Value!.SetSaleMultiple(command.Multiple);

        return set.IsFailure ? set : await unitOfWork.SaveChangesAsync(ct);
    }
}
