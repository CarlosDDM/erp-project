using MediatR;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Products.Packagings.DeletePackaging;

public sealed class DeletePackagingHandler(IProductRepository products, IProductPackagingRepository packagings,
    IUnitOfWork unitOfWork) : IRequestHandler<DeletePackagingCommand, Result>
{
    public async Task<Result> Handle(DeletePackagingCommand command, CancellationToken ct)
    {
        var product = await products.FindProductAsync(command.ProductId, ct);

        if (product.IsFailure)
            return Result.Fail(product.Error, product.ErrorType);

        var packaging = await packagings.FindForUpdateAsync(command.ProductId, command.Id, ct);

        if (packaging is null)
            return PackagingRules.NotFound();

        // Uma venda gravada no mesmo instante esbarra na chave estrangeira, e a exclusão é recusada.
        if (await packagings.IsUsedAsync(packaging.Id, ct))
            packaging.SetActive(false);
        else
            packagings.Remove(packaging);

        product.Value!.Touch();
        return await unitOfWork.SaveChangesAsync(ct);
    }
}
