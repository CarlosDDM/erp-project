using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Products.Packagings;

/// <summary>O que os comandos de embalagem têm em comum: o produto, o código livre e a loja do preço.</summary>
internal static class PackagingRules
{
    public const string BarcodeTaken = "O código de barras já existe.";

    public static Result NotFound() => Result.Fail("Embalagem não encontrada.", ErrorType.NotFound);

    public static async Task<Result<Product>> FindProductAsync(this IProductRepository products, int id,
        CancellationToken ct)
        => await products.FindForUpdateAsync(id, ct) is { } product
            ? Result<Product>.Ok(product)
            : Result<Product>.Fail("Produto não encontrado.", ErrorType.NotFound);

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
