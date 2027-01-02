using Erp.Domain.Common;

namespace Erp.Domain.Rules;

/// <summary>Percentuais com 2 casas: 50 significa 50%.</summary>
public static class PriceMath
{
    public const decimal MaxMarkup = 9_999.99m;

    /// <summary>Lucro sobre o custo; nulo quando não há custo.</summary>
    public static decimal? Markup(decimal price, decimal cost) => Percent(price - cost, cost);

    /// <summary>Lucro sobre o preço; nulo quando não há preço.</summary>
    public static decimal? Margin(decimal price, decimal cost) => Percent(price - cost, price);

    public static decimal? Percent(decimal part, decimal total)
        => total <= 0 ? null : decimal.Round(part / total * 100, 2, MidpointRounding.AwayFromZero);

    public static decimal RecommendedPrice(decimal cost, decimal markupPercent)
        => Math.Max(0.01m, decimal.Round(cost * (1 + markupPercent / 100), 2, MidpointRounding.AwayFromZero));

    public static Result ValidateMarkup(decimal? markupPercent)
    {
        if (markupPercent is < 0 or > MaxMarkup)
            return Result.Fail($"O markup deve ficar entre 0 e {MaxMarkup:0.##}%.");

        if (markupPercent is decimal markup && decimal.Round(markup, 2) != markup)
            return Result.Fail("O markup deve ter no máximo 2 casas decimais.");

        return Result.Ok();
    }
}
