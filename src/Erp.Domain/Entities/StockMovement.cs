using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Domain.Entities;

public sealed class StockMovement
{
    public int Id { get; private set; }
    public int CompanyId { get; private set; }
    public int ProductId { get; private set; }
    public int UserId { get; private set; }
    public StockMovementType Type { get; private set; }
    public decimal Quantity { get; private set; }
    public int? OrderId { get; private set; }
    public int? DevolutionId { get; private set; }
    public int? TransferId { get; private set; }
    public string? Reason { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private StockMovement() { }

    private StockMovement(int companyId, int productId, int userId, StockMovementType type, decimal quantity,
        int? orderId, int? devolutionId, int? transferId, string? reason)
    {
        this.CompanyId = companyId;
        this.ProductId = productId;
        this.UserId = userId;
        this.Type = type;
        this.Quantity = quantity;
        this.OrderId = orderId;
        this.DevolutionId = devolutionId;
        this.TransferId = transferId;
        this.Reason = reason;
        this.CreatedAt = DateTime.UtcNow;
    }

    public static Result<StockMovement> Create(int companyId, int productId, int userId, StockMovementType type, decimal quantity,
        int? orderId = null, int? devolutionId = null, int? transferId = null, string? reason = null)
    {
        if (companyId <= 0)
            return Result<StockMovement>.Fail("O Id da empresa é obrigatório e não pode ser negativo.");

        if (productId <= 0)
            return Result<StockMovement>.Fail("O Id do produto é obrigatório e não pode ser negativo.");

        if (userId <= 0)
            return Result<StockMovement>.Fail("O Id do usuário é obrigatório e não pode ser negativo.");

        if (orderId is not null && orderId <= 0)
            return Result<StockMovement>.Fail("O Id do pedido não pode ser zerado ou negativo.");

        if (devolutionId is not null && devolutionId <= 0)
            return Result<StockMovement>.Fail("O Id da devolução não pode ser zerado ou negativo.");

        if (transferId is not null && transferId <= 0)
            return Result<StockMovement>.Fail("O Id da transferência não pode ser zerado ou negativo.");

        if (!Enum.IsDefined<StockMovementType>(type))
            return Result<StockMovement>.Fail($"Tipo de movimentação inválido: {type}");

        if (quantity == 0)
            return Result<StockMovement>.Fail("A quantidade da movimentação não pode ser zero.");

        if (decimal.Round(quantity, 3) != quantity)
            return Result<StockMovement>.Fail("A quantidade deve ter no máximo 3 casas decimais.");

        if (type is StockMovementType.Purchase or StockMovementType.Devolution or StockMovementType.TransferIn && quantity < 0)
            return Result<StockMovement>.Fail("A quantidade deve ser positiva para movimentações de entrada.");

        if (type is StockMovementType.Sale or StockMovementType.TransferOut && quantity > 0)
            return Result<StockMovement>.Fail("A quantidade deve ser negativa para movimentações de saída.");

        if (type == StockMovementType.Adjustment && string.IsNullOrWhiteSpace(reason))
            return Result<StockMovement>.Fail("O motivo é obrigatório para ajustes de estoque.");

        if (reason is not null && reason.Length > 500)
            return Result<StockMovement>.Fail("O motivo não pode ter mais que 500 caracteres.");

        if (type == StockMovementType.Sale && orderId is null)
            return Result<StockMovement>.Fail("O Id do pedido é obrigatório para vendas.");

        if (type == StockMovementType.Devolution && devolutionId is null)
            return Result<StockMovement>.Fail("O Id da devolução é obrigatório para devoluções.");

        if (type is StockMovementType.TransferIn or StockMovementType.TransferOut && transferId is null)
            return Result<StockMovement>.Fail("O Id da transferência é obrigatório para transferências.");

        return Result<StockMovement>.Ok(new StockMovement(companyId, productId, userId, type, quantity,
            orderId, devolutionId, transferId, reason));
    }
}
