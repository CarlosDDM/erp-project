using MediatR;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Products.Packagings.CreatePackaging;

public sealed class CreatePackagingHandler(IProductRepository products, IProductPackagingRepository packagings,
    ICompanyRepository companies, IUnitOfWork unitOfWork) : IRequestHandler<CreatePackagingCommand, Result<int>>
{
    public async Task<Result<int>> Handle(CreatePackagingCommand command, CancellationToken ct)
    {
        var product = await products.FindProductAsync(command.ProductId, ct);

        if (product.IsFailure)
            return Result<int>.Fail(product.Error, product.ErrorType);

        if (product.Value!.Type != ProductType.Unit)
            return Result<int>.Fail("Só produto por unidade tem embalagem.");

        var barcode = string.IsNullOrWhiteSpace(command.Barcode) ? null : command.Barcode.Trim();
        var created = ProductPackaging.Create(command.ProductId, command.Name, command.Units, barcode);

        if (created.IsFailure)
            return Result<int>.Fail(created.Error, created.ErrorType);

        if (barcode is not null && await products.ExistsBarcodeAsync(barcode, ct))
            return Result<int>.Fail(PackagingRules.BarcodeTaken, ErrorType.Conflict);

        var packaging = created.Value!;

        if (command.Price is not null)
        {
            var price = await companies.BuildPriceAsync(0, command.Price, command.CompanyId, ct);

            if (price.IsFailure)
                return Result<int>.Fail(price.Error, price.ErrorType);

            packaging.AddPrice(price.Value!);
        }

        packagings.Add(packaging);
        // Quem consulta só os produtos alterados precisa ver a embalagem nova.
        product.Value.Touch();

        var saved = await unitOfWork.SaveChangesAsync(ct);

        return saved.IsFailure ? Result<int>.Fail(saved.Error, saved.ErrorType) : Result<int>.Ok(packaging.Id);
    }
}
