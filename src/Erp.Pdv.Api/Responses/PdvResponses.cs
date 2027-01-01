using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Enums;

namespace Erp.Pdv.Api.Responses;

// O PDV recebe só o que as telas dele mostram: sem custo, markup, lucro nem dados de cadastro.

public sealed record PdvPriceResponse(decimal Price);

public sealed record PdvPackagingResponse(int Id, string Name, int Units, string? Barcode, decimal? Price);

public sealed record PdvProductResponse(
    int Id,
    string? Barcode,
    string Name,
    string? Brand,
    ProductType Type,
    string? ImageUrl,
    PdvPriceResponse? CurrentPrice,
    IReadOnlyList<ProductBlockResponse> Blocks,
    int? CategoryId,
    int? SaleMultiple,
    IReadOnlyList<PdvPackagingResponse> Packagings,
    int? ScannedPackagingId)
{
    public static PdvProductResponse From(ProductResponse product) => new(
        product.Id,
        product.Barcode,
        product.Name,
        product.Brand,
        product.Type,
        product.ImageUrl,
        product.CurrentPrice is null ? null : new PdvPriceResponse(product.CurrentPrice.Price),
        // Bloqueio de entrada no estoque não interessa ao caixa.
        product.Blocks.Where(b => b.Type == ProductBlockType.Sale).ToList(),
        product.CategoryId,
        product.SaleMultiple,
        (product.Packagings ?? [])
            .Where(p => p.IsActive)
            .Select(p => new PdvPackagingResponse(p.Id, p.Name, p.Units, p.Barcode, p.Price))
            .ToList(),
        product.ScannedPackagingId);
}

/// <summary>Departamento, seção ou categoria, sem o markup.</summary>
public sealed record PdvCategoryResponse(int Id, string Name, List<PdvCategoryResponse> Children)
{
    public static PdvCategoryResponse From(CategoryTreeResponse category)
        => new(category.Id, category.Name, category.Children.Select(From).ToList());
}

public sealed record PdvStoreResponse(int Id, string Name);

public sealed record PdvOperatorResponse(int Id, string Name, List<int> CompanyIds);

/// <summary>Lojas e operadores ativos, para escolher quem está no caixa.</summary>
public sealed record PdvEntryResponse(List<PdvStoreResponse> Stores, List<PdvOperatorResponse> Operators);

public sealed record FindPdvProductRequest : PagedRequest
{
    public int? CompanyId { get; init; }

    /// <summary>Parte do nome ou da marca, ou o código de barras inteiro.</summary>
    public string? Search { get; init; }

    /// <summary>Departamento, seção ou categoria, com os níveis abaixo.</summary>
    public int? CategoryId { get; init; }
}
