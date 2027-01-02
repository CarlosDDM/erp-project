namespace Erp.Domain.ReadModels;

/// <summary>Custo e preço vigente de um produto em uma loja, com o markup definido no próprio produto.</summary>
public sealed record ProductPricing(
    int ProductId,
    string ProductName,
    string? Barcode,
    int? CategoryId,
    decimal? MarkupPercent,
    decimal? RealCost,
    decimal? NetCost,
    decimal? CurrentPrice);
