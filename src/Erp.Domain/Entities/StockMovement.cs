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
    public int? PurchasingId { get; private set; }
    public string? Reason { get; private set; }
    public DateTime CreatedAt { get; private set; }

    /// <summary>Preenchido quando o pedido é gravado junto com a movimentação.</summary>
    public Order? Order { get; private set; }

    /// <summary>Preenchida quando a devolução é gravada junto com a movimentação.</summary>
    public Devolution? Devolution { get; private set; }

    /// <summary>Preenchida quando a compra é gravada junto com a movimentação.</summary>
    public SupplierPurchasing? Purchasing { get; private set; }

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
        => Build(companyId, productId, userId, type, quantity, orderId, devolutionId, transferId, reason, null, null, null);

    /// <summary>Cria a movimentação de um pedido que pode ainda não ter Id (gravado na mesma transação).</summary>
    public static Result<StockMovement> CreateForOrder(int companyId, int productId, int userId, StockMovementType type,
        decimal quantity, Order order, string? reason = null)
    {
        if (order is null)
            return Result<StockMovement>.Fail("O pedido é obrigatório.");

        return Build(companyId, productId, userId, type, quantity, null, null, null, reason, order, null, null);
    }

    /// <summary>Cria a movimentação de uma devolução que pode ainda não ter Id (gravada na mesma transação).</summary>
    public static Result<StockMovement> CreateForDevolution(int companyId, int productId, int userId, StockMovementType type,
        decimal quantity, Devolution devolution, string? reason = null)
    {
        if (devolution is null)
            return Result<StockMovement>.Fail("A devolução é obrigatória.");

        return Build(companyId, productId, userId, type, quantity, null, null, null, reason, null, devolution, null);
    }

    /// <summary>Cria a movimentação de uma compra que pode ainda não ter Id (gravada na mesma transação).</summary>
    public static Result<StockMovement> CreateForPurchasing(int companyId, int productId, int userId, StockMovementType type,
        decimal quantity, SupplierPurchasing purchasing, string? reason = null)
    {
        if (purchasing is null)
            return Result<StockMovement>.Fail("A compra é obrigatória.");

        return Build(companyId, productId, userId, type, quantity, null, null, null, reason, null, null, purchasing);
    }

    private static Result<StockMovement> Build(int companyId, int productId, int userId, StockMovementType type, decimal quantity,
        int? orderId, int? devolutionId, int? transferId, string? reason, Order? order, Devolution? devolution,
        SupplierPurchasing? purchasing)
    {
        // Documento já gravado entra só pelo Id, para o EF não tentar inseri-lo de novo.
        if (order is { Id: > 0 })
        {
            orderId = order.Id;
            order = null;
        }

        if (devolution is { Id: > 0 })
        {
            devolutionId = devolution.Id;
            devolution = null;
        }

        int? purchasingId = null;

        if (purchasing is { Id: > 0 })
        {
            purchasingId = purchasing.Id;
            purchasing = null;
        }

        var hasOrder = orderId is not null || order is not null;
        var hasDevolution = devolutionId is not null || devolution is not null;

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

        if (type is StockMovementType.Purchase or StockMovementType.Devolution or StockMovementType.TransferIn or StockMovementType.SaleCancellation && quantity < 0)
            return Result<StockMovement>.Fail("A quantidade deve ser positiva para movimentações de entrada.");

        if (type is StockMovementType.Sale or StockMovementType.TransferOut or StockMovementType.PurchaseReversal && quantity > 0)
            return Result<StockMovement>.Fail("A quantidade deve ser negativa para movimentações de saída.");

        if (type == StockMovementType.Adjustment && string.IsNullOrWhiteSpace(reason))
            return Result<StockMovement>.Fail("O motivo é obrigatório para ajustes de estoque.");

        if (reason is not null && reason.Length > 500)
            return Result<StockMovement>.Fail("O motivo não pode ter mais que 500 caracteres.");

        if (type == StockMovementType.Sale && !hasOrder)
            return Result<StockMovement>.Fail("O Id do pedido é obrigatório para vendas.");

        if (type == StockMovementType.SaleCancellation && !hasOrder)
            return Result<StockMovement>.Fail("O Id do pedido é obrigatório para cancelamentos de venda.");

        if (type == StockMovementType.Devolution && !hasDevolution)
            return Result<StockMovement>.Fail("O Id da devolução é obrigatório para devoluções.");

        if (type is StockMovementType.TransferIn or StockMovementType.TransferOut && transferId is null)
            return Result<StockMovement>.Fail("O Id da transferência é obrigatório para transferências.");

        return Result<StockMovement>.Ok(new StockMovement(companyId, productId, userId, type, quantity,
            orderId, devolutionId, transferId, reason)
        {
            Order = order,
            Devolution = devolution,
            PurchasingId = purchasingId,
            Purchasing = purchasing
        });
    }
}
