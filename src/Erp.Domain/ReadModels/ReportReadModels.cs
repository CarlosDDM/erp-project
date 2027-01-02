namespace Erp.Domain.ReadModels;

public enum SalesDimension
{
    Product,
    CategoryNode,
    Brand,
    Company,
    User,
    Day
}

/// <summary>
/// Vendas pagas somadas por uma dimensão, já sem as devoluções aprovadas. Id, Name ou Day identificam a linha,
/// conforme a dimensão. RevenueWithoutCost é a parte vendida sem custo conhecido.
/// </summary>
public sealed class SalesAggregate
{
    public int? Id { get; init; }
    public string? Name { get; init; }
    /// <summary>Só na dimensão de produto.</summary>
    public int? CategoryId { get; init; }
    public DateTime? Day { get; init; }
    public decimal Quantity { get; init; }
    public decimal Revenue { get; init; }
    public decimal NetCost { get; init; }
    public decimal RevenueWithoutCost { get; init; }
}

/// <summary>Saldo positivo de um produto em uma loja, com custo médio e preço vigente.</summary>
public sealed record StockPosition(
    int ProductId,
    string ProductName,
    string? Brand,
    int? CategoryId,
    int CompanyId,
    string CompanyName,
    decimal Quantity,
    decimal? RealCost,
    decimal? NetCost,
    DateTime? AverageEntryAt,
    decimal? CurrentPrice);
