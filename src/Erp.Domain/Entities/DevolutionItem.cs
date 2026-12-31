using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Domain.Entities;

public sealed class DevolutionItem
{
    public int Id { get; private set; }
    public int DevolutionId { get; private set; }
    public int OrderItemId { get; private set; }
    public decimal Quantity { get; private set; }
    public DevolutionItemStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private DevolutionItem() { }

    private DevolutionItem(int devolutionId, int orderItemId, decimal quantity)
    {
        this.DevolutionId = devolutionId;
        this.OrderItemId = orderItemId;
        this.Quantity = quantity;
        this.Status = DevolutionItemStatus.Pending;
        this.CreatedAt = DateTime.UtcNow;
    }

    public static Result<DevolutionItem> Create(int devolutionId, int orderItemId, decimal quantity)
    {
        if (devolutionId <= 0)
            return Result<DevolutionItem>.Fail("O Id da devolução é obrigatório e não pode ser negativo.");

        if (orderItemId <= 0)
            return Result<DevolutionItem>.Fail("O Id do item do pedido é obrigatório e não pode ser negativo.");

        if (quantity <= 0)
            return Result<DevolutionItem>.Fail("A quantidade não pode ser menor ou igual a 0.");

        if (decimal.Round(quantity, 3) != quantity)
            return Result<DevolutionItem>.Fail("A quantidade deve ter no máximo 3 casas decimais.");

        return Result<DevolutionItem>.Ok(new DevolutionItem(devolutionId, orderItemId, quantity));
    }
}
