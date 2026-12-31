using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Domain.Entities;

public sealed class DevolutionItem
{
    public int Id { get; private set; }
    public int DevolutionId { get; private set; }
    public int OrderItemId { get; private set; }
    public decimal Quantity { get; private set; }
    /// <summary>Falso para mercadoria avariada: a aprovação reembolsa, mas não volta ao estoque.</summary>
    public bool ReturnToStock { get; private set; }

    /// <summary>Calculado no registro sobre o que foi de fato pago, já com o desconto.</summary>
    public decimal RefundAmount { get; private set; }

    public DevolutionItemStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private DevolutionItem() { }

    private DevolutionItem(int devolutionId, int orderItemId, decimal quantity, bool returnToStock, decimal refundAmount)
    {
        this.ReturnToStock = returnToStock;
        this.RefundAmount = refundAmount;
        this.DevolutionId = devolutionId;
        this.OrderItemId = orderItemId;
        this.Quantity = quantity;
        this.Status = DevolutionItemStatus.Pending;
        this.CreatedAt = DateTime.UtcNow;
    }

    public static Result<DevolutionItem> Create(int devolutionId, int orderItemId, decimal quantity,
        bool returnToStock = true, decimal refundAmount = 0)
    {
        if (devolutionId <= 0)
            return Result<DevolutionItem>.Fail("O Id da devolução é obrigatório e não pode ser negativo.");

        return CreateLine(devolutionId, orderItemId, quantity, returnToStock, refundAmount);
    }

    /// <summary>Usado pela devolução ainda sem Id (o EF preenche a chave ao gravar).</summary>
    internal static Result<DevolutionItem> CreateLine(int devolutionId, int orderItemId, decimal quantity,
        bool returnToStock, decimal refundAmount)
    {
        if (orderItemId <= 0)
            return Result<DevolutionItem>.Fail("O Id do item do pedido é obrigatório e não pode ser negativo.");

        if (quantity <= 0)
            return Result<DevolutionItem>.Fail("A quantidade não pode ser menor ou igual a 0.");

        if (decimal.Round(quantity, 3) != quantity)
            return Result<DevolutionItem>.Fail("A quantidade deve ter no máximo 3 casas decimais.");

        if (refundAmount < 0 || decimal.Round(refundAmount, 2) != refundAmount)
            return Result<DevolutionItem>.Fail("O valor do reembolso deve ser positivo e ter no máximo 2 casas decimais.");

        return Result<DevolutionItem>.Ok(
            new DevolutionItem(devolutionId, orderItemId, quantity, returnToStock, refundAmount));
    }

    /// <summary>A validação do estado é feita pela devolução.</summary>
    internal void SetRefund(decimal amount) => this.RefundAmount = amount;

    internal void Approve() => this.Status = DevolutionItemStatus.Approved;

    internal void Cancel() => this.Status = DevolutionItemStatus.Canceled;
}
