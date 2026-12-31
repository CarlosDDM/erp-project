using Erp.Domain.Common;

namespace Erp.Domain.Entities;

public sealed class StockTransferItem
{
    public int Id { get; private set; }
    public int TransferId { get; private set; }
    public int ProductId { get; private set; }
    public decimal Quantity { get; private set; }

    private StockTransferItem() { }

    private StockTransferItem(int productId, decimal quantity)
    {
        this.ProductId = productId;
        this.Quantity = quantity;
    }

    public static Result<StockTransferItem> Create(int productId, decimal quantity)
    {
        if (productId <= 0)
            return Result<StockTransferItem>.Fail("O Id do produto é obrigatório e não pode ser negativo.");

        if (quantity <= 0)
            return Result<StockTransferItem>.Fail("A quantidade não pode ser menor ou igual a 0.");

        if (decimal.Round(quantity, 3) != quantity)
            return Result<StockTransferItem>.Fail("A quantidade deve ter no máximo 3 casas decimais.");

        return Result<StockTransferItem>.Ok(new StockTransferItem(productId, quantity));
    }
}
