using MediatR;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Products.Packagings.UpdatePackaging;

public sealed class UpdatePackagingHandler(IProductRepository products, IProductPackagingRepository packagings,
    IUnitOfWork unitOfWork) : IRequestHandler<UpdatePackagingCommand, Result>
{
    public async Task<Result> Handle(UpdatePackagingCommand command, CancellationToken ct)
    {
        var product = await products.FindProductAsync(command.ProductId, ct);

        if (product.IsFailure)
            return Result.Fail(product.Error, product.ErrorType);

        var packaging = await packagings.FindForUpdateAsync(command.ProductId, command.Id, ct);

        if (packaging is null)
            return PackagingRules.NotFound();

        if (command.IsActive && product.Value!.Type != ProductType.Unit)
            return Result.Fail("Só produto por unidade tem embalagem.");

        var barcode = string.IsNullOrWhiteSpace(command.Barcode) ? null : command.Barcode.Trim();
        // Desativada não ocupa o código: ao voltar, ele precisa estar livre.
        var takesCode = command.IsActive && barcode is not null && (barcode != packaging.Barcode || !packaging.IsActive);

        var changed = packaging.Change(command.Name, command.Units, barcode);

        if (changed.IsFailure)
            return changed;

        if (takesCode && await products.ExistsBarcodeAsync(barcode!, ct))
            return Result.Fail(PackagingRules.BarcodeTaken, ErrorType.Conflict);

        packaging.SetActive(command.IsActive);
        product.Value!.Touch();
        return await unitOfWork.SaveChangesAsync(ct);
    }
}
