using MediatR;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using ProductEntity = Erp.Domain.Entities.Product;

namespace Erp.Application.Commands.Product.Packagings;

/// <summary>O que os comandos de embalagem têm em comum: o produto, o código livre e a loja do preço.</summary>
internal static class PackagingRules
{
    public const string BarcodeTaken = "O código de barras já existe.";

    public static Result NotFound() => Result.Fail("Embalagem não encontrada.", ErrorType.NotFound);

    public static async Task<Result<ProductEntity>> FindProductAsync(this IProductRepository products, int id,
        CancellationToken ct)
        => await products.FindForUpdateAsync(id, ct) is { } product
            ? Result<ProductEntity>.Ok(product)
            : Result<ProductEntity>.Fail("Produto não encontrado.", ErrorType.NotFound);

    public static async Task<Result<PackagingPrice>> BuildPriceAsync(this ICompanyRepository companies, int packagingId,
        decimal? price, int? companyId, CancellationToken ct)
    {
        if (companyId is > 0)
        {
            var company = await companies.FirstOrDefaultAsync(companyId.Value, ct);

            if (company is null || company.IsDisabled)
                return Result<PackagingPrice>.Fail(company is null ? "Loja não encontrada." : "A loja está inativa.");
        }

        return PackagingPrice.Create(packagingId, price, companyId);
    }
}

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

public sealed class SetPackagingPriceHandler(IProductRepository products, IProductPackagingRepository packagings,
    ICompanyRepository companies, IUnitOfWork unitOfWork) : IRequestHandler<SetPackagingPriceCommand, Result>
{
    public async Task<Result> Handle(SetPackagingPriceCommand command, CancellationToken ct)
    {
        var product = await products.FindProductAsync(command.ProductId, ct);

        if (product.IsFailure)
            return Result.Fail(product.Error, product.ErrorType);

        if (await packagings.FindForUpdateAsync(command.ProductId, command.Id, ct) is null)
            return PackagingRules.NotFound();

        var price = await companies.BuildPriceAsync(command.Id, command.Price, command.CompanyId, ct);

        if (price.IsFailure)
            return Result.Fail(price.Error, price.ErrorType);

        packagings.Add(price.Value!);
        product.Value!.Touch();
        return await unitOfWork.SaveChangesAsync(ct);
    }
}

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
