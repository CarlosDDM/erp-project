namespace Erp.Domain.ValueObjects;

/// <summary>
/// Custo unitário da mercadoria. Real é o que foi pago (preço - desconto + frete + IPI/ST);
/// líquido é o real menos os impostos recuperáveis e é a base de preço, lucro e margem.
/// </summary>
public sealed record StockCost(decimal Real, decimal Net)
{
    public const int Decimals = 4;
}
