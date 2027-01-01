using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Responses;

public sealed record ProductResponse(
    int Id,
    string? Barcode,
    string Name,
    string? Brand,
    ProductType Type,
    string? ImageUrl,
    SellingPriceResponse? CurrentPrice,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    IReadOnlyList<ProductBlockResponse> Blocks,
    int? CategoryId = null,
    /// <summary>Saldo na loja informada; nulo sem loja e fora da listagem.</summary>
    decimal? StockQuantity = null
);

/// <summary>Sem loja, o bloqueio vale para todas.</summary>
public sealed record ProductBlockResponse(ProductBlockType Type, int? CompanyId, string? Reason)
{
    public static IReadOnlyList<ProductBlockResponse> From(Product product)
        => product.Blocks
            .OrderBy(b => b.Type)
            .ThenBy(b => b.CompanyId)
            .Select(b => new ProductBlockResponse(b.Type, b.CompanyId, b.Reason))
            .ToList();
}