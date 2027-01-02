using Erp.Application.Services;
using Erp.Domain.ReadModels;
using Erp.Domain.Rules;

namespace Erp.Application.DTOs.Responses;

/// <summary>
/// Markup e margem atuais usam o custo líquido. Sem custo ou sem markup definido, o preço recomendado é nulo.
/// TargetMarkupSource: Simulation, Product, Category, Section ou Department.
/// </summary>
public sealed record PricingResponse(
    int ProductId,
    string ProductName,
    string? Barcode,
    int? CategoryId,
    decimal? RealCost,
    decimal? NetCost,
    decimal? CurrentPrice,
    decimal? CurrentMarkupPercent,
    decimal? CurrentMarginPercent,
    decimal? TargetMarkupPercent,
    string? TargetMarkupSource,
    decimal? RecommendedPrice,
    decimal? RecommendedMarginPercent
)
{
    public static PricingResponse From(ProductPricing pricing, CategoryIndex categories, decimal? simulatedMarkup = null)
    {
        var inherited = categories.FindMarkupSource(pricing.CategoryId);
        var markup = simulatedMarkup ?? pricing.MarkupPercent ?? inherited?.MarkupPercent;

        var source = simulatedMarkup is not null ? "Simulation"
            : pricing.MarkupPercent is not null ? "Product"
            : inherited?.Level.ToString();

        decimal? recommended = pricing.NetCost is decimal cost && markup is decimal target
            ? PriceMath.RecommendedPrice(cost, target)
            : null;

        return new PricingResponse(
            pricing.ProductId,
            pricing.ProductName,
            pricing.Barcode,
            pricing.CategoryId,
            pricing.RealCost,
            pricing.NetCost,
            pricing.CurrentPrice,
            Compare(pricing.CurrentPrice, pricing.NetCost, PriceMath.Markup),
            Compare(pricing.CurrentPrice, pricing.NetCost, PriceMath.Margin),
            markup,
            source,
            recommended,
            Compare(recommended, pricing.NetCost, PriceMath.Margin));
    }

    private static decimal? Compare(decimal? price, decimal? cost, Func<decimal, decimal, decimal?> calculate)
        => price is decimal p && cost is decimal c ? calculate(p, c) : null;
}
