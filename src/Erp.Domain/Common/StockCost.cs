namespace Erp.Domain.Common;

/// <summary>
/// Custo unitário da mercadoria. Real é o que foi pago (preço - desconto + frete + IPI/ST);
/// líquido é o real menos os impostos recuperáveis e é a base de preço, lucro e margem.
/// </summary>
public sealed record StockCost(decimal Real, decimal Net)
{
    public const int Decimals = 4;
}

/// <summary>O que uma entrada estornada tinha feito no custo médio.</summary>
/// <param name="CostedQuantity">Quantas unidades entraram com custo.</param>
/// <param name="Cost">Custo unitário delas.</param>
/// <param name="Previous">Média de antes da entrada; nulo quando não havia.</param>
/// <param name="LaterEntries">Houve outra entrada do produto na loja depois desta.</param>
public sealed record CostReversal(decimal CostedQuantity, StockCost Cost, StockCost? Previous, bool LaterEntries);
