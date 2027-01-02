using Erp.Domain.ValueObjects;

namespace Erp.Domain.Entities;

/// <summary>O que a conclusão pôs no estoque, por produto, com o custo de antes: é a base do estorno.</summary>
public sealed class GoodsReceiptEntry
{
    public int Id { get; private set; }
    public int ReceiptId { get; private set; }
    public int ProductId { get; private set; }
    public decimal Quantity { get; private set; }

    /// <summary>Quanto da quantidade entrou com custo; o resto não mexeu na média.</summary>
    public decimal CostedQuantity { get; private set; }

    public decimal? UnitRealCost { get; private set; }
    public decimal? UnitNetCost { get; private set; }
    public decimal? PreviousRealCost { get; private set; }
    public decimal? PreviousNetCost { get; private set; }

    private GoodsReceiptEntry() { }

    public GoodsReceiptEntry(int productId, decimal quantity, decimal costedQuantity, StockCost? cost,
        StockCost? previous)
    {
        ProductId = productId;
        Quantity = quantity;
        CostedQuantity = costedQuantity;
        UnitRealCost = cost?.Real;
        UnitNetCost = cost?.Net;
        PreviousRealCost = previous?.Real;
        PreviousNetCost = previous?.Net;
    }
}
