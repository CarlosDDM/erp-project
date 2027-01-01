using Erp.Domain.Entities;

namespace Erp.Application.DTOs.Responses;

/// <summary>
/// Price é o que a loja cobra hoje pela embalagem: o preço próprio (OwnPrice) ou as unidades vezes o preço da
/// unidade. Nulo quando não há nenhum dos dois.
/// </summary>
public sealed record ProductPackagingResponse(
    int Id,
    string Name,
    int Units,
    string? Barcode,
    decimal? Price,
    decimal? OwnPrice,
    bool IsActive)
{
    /// <summary>Precisa das embalagens carregadas com os preços da loja (ou da rede, sem loja).</summary>
    public static IReadOnlyList<ProductPackagingResponse> From(Product product, Company? company)
    {
        var unit = (company is null ? product.CurrentPrice : product.GetCurrentPriceForCompany(company))?.Price;

        return product.Packagings
            .OrderBy(p => p.Units)
            .ThenBy(p => p.Name)
            .ThenBy(p => p.Id)
            .Select(p => From(p, unit, company))
            .ToList();
    }

    public static ProductPackagingResponse From(ProductPackaging packaging, decimal? unitPrice, Company? company)
    {
        var own = packaging.CurrentOwnPrice(company?.Id, company?.ParentCompanyId)?.Price;

        return new ProductPackagingResponse(packaging.Id, packaging.Name, packaging.Units, packaging.Barcode,
            own ?? unitPrice * packaging.Units, own, packaging.IsActive);
    }
}

public sealed record PackagingCreatedResponse(int Id);
