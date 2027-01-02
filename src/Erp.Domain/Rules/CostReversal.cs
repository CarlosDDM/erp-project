using Erp.Domain.ValueObjects;

namespace Erp.Domain.Rules;

/// <summary>O que uma entrada estornada tinha feito no custo médio.</summary>
/// <param name="CostedQuantity">Quantas unidades entraram com custo.</param>
/// <param name="Cost">Custo unitário delas.</param>
/// <param name="Previous">Média de antes da entrada; nulo quando não havia.</param>
/// <param name="LaterEntries">Houve outra entrada do produto na loja depois desta.</param>
public sealed record CostReversal(decimal CostedQuantity, StockCost Cost, StockCost? Previous, bool LaterEntries);
