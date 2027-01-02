using Erp.Domain.Common;
using Erp.Domain.Rules;
using Erp.Domain.ValueObjects;

namespace Erp.Domain.Entities;

public sealed class Stock
{
    public int Id { get; private set; }
    public int CompanyId { get; private set; }
    public int ProductId { get; private set; }
    public decimal Quantity { get; private set; }

    /// <summary>Custo médio ponderado por unidade; nulo até a primeira entrada com custo.</summary>
    public decimal? RealCost { get; private set; }
    public decimal? NetCost { get; private set; }

    /// <summary>Data média de entrada do saldo atual, ponderada pela quantidade. Base do custo financeiro.</summary>
    public DateTime? AverageEntryAt { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private Stock() { }

    private Stock(int companyId, int productId, decimal quantity)
    {
        this.CompanyId = companyId;
        this.ProductId = productId;
        this.Quantity = quantity;
        this.CreatedAt = DateTime.UtcNow;
    }

    public static Result<Stock> Create(int companyId, int productId, decimal quantity)
    {
        if (companyId <= 0)
            return Result<Stock>.Fail("Informe uma loja válida.");

        if (productId <= 0)
            return Result<Stock>.Fail("Informe um produto válido.");

        if (quantity < 0)
            return Result<Stock>.Fail("A quantidade não pode ser negativa.");

        if (decimal.Round(quantity, 3) != quantity)
            return Result<Stock>.Fail("A quantidade deve ter no máximo 3 casas decimais.");

        return Result<Stock>.Ok(new Stock(companyId, productId, quantity));
    }

    public StockCost? Cost => this.RealCost is decimal real && this.NetCost is decimal net ? new StockCost(real, net) : null;

    /// <summary>
    /// Saídas não mudam o custo médio. Entradas com custo entram na média; sem custo (retorno de venda,
    /// ajuste de inventário) mantêm a média atual.
    /// </summary>
    public Result ApplyMovement(decimal quantity, StockCost? cost = null, DateTime? acquiredAt = null)
    {
        if (quantity == 0)
            return Result.Fail("A quantidade da movimentação não pode ser zero.");

        if (decimal.Round(quantity, 3) != quantity)
            return Result.Fail("A quantidade deve ter no máximo 3 casas decimais.");

        if (this.Quantity + quantity < 0)
            return Result.Fail("Estoque insuficiente para a movimentação.");

        if (cost is not null && (cost.Real <= 0 || cost.Net <= 0))
            return Result.Fail("O custo deve ser maior que zero.");

        if (quantity > 0)
            RegisterEntry(quantity, cost, acquiredAt ?? DateTime.UtcNow);

        this.Quantity += quantity;
        this.UpdatedAt = DateTime.UtcNow;
        return Result.Ok();
    }

    /// <summary>
    /// Tira da média uma entrada estornada. Sem outra entrada depois dela, a média volta exatamente a ser a de
    /// antes, mesmo que já tenha havido venda. Com outra entrada depois, sai o valor que a estornada tinha somado:
    /// (saldo × média − unidades × custo dela) ÷ (saldo − unidades). Quando a conta não dá um custo positivo, a
    /// média fica como está.
    /// </summary>
    /// <param name="quantityBefore">O saldo antes da saída do estorno.</param>
    /// <param name="reversal">O que a entrada tinha feito.</param>
    public void ReverseCost(decimal quantityBefore, CostReversal reversal)
    {
        if (!reversal.LaterEntries && reversal.Previous is { } previous)
        {
            this.RealCost = previous.Real;
            this.NetCost = previous.Net;
            return;
        }

        var remaining = quantityBefore - reversal.CostedQuantity;

        decimal? Without(decimal? average, decimal entry)
        {
            if (average is not decimal current || remaining <= 0)
                return average;

            var cost = decimal.Round((quantityBefore * current - reversal.CostedQuantity * entry) / remaining,
                StockCost.Decimals, MidpointRounding.AwayFromZero);
            return cost > 0 ? cost : average;
        }

        this.RealCost = Without(this.RealCost, reversal.Cost.Real);
        this.NetCost = Without(this.NetCost, reversal.Cost.Net);
    }

    private void RegisterEntry(decimal quantity, StockCost? cost, DateTime acquiredAt)
    {
        var share = quantity / (this.Quantity + quantity);

        if (cost is not null)
        {
            this.RealCost = Blend(this.RealCost, cost.Real, share);
            this.NetCost = Blend(this.NetCost, cost.Net, share);
        }

        this.AverageEntryAt = this.AverageEntryAt is DateTime current && this.Quantity > 0
            ? current.AddTicks((long)((acquiredAt - current).Ticks * share))
            : acquiredAt;
    }

    // Saldo anterior sem custo conhecido assume o custo da entrada.
    private static decimal Blend(decimal? current, decimal entry, decimal share)
        => decimal.Round((current ?? entry) * (1 - share) + entry * share, StockCost.Decimals, MidpointRounding.AwayFromZero);
}
