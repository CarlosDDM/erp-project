using Erp.Domain.Entities;

namespace Erp.Domain.ValueObjects;

/// <summary>Quanto de cada valor da nota coube a uma linha.</summary>
public sealed record ReceiptItemCost(GoodsReceiptItem Item, decimal Discount, decimal Freight, decimal AddedTaxes,
    decimal RecoverableTaxes)
{
    public decimal Real => Item.Total - Discount + Freight + AddedTaxes;
    public decimal Net => Real - RecoverableTaxes;
}
