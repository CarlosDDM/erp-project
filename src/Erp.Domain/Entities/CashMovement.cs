using Erp.Domain.Enums;

namespace Erp.Domain.Entities;

/// <summary>Criada somente pela sessão de caixa.</summary>
public sealed class CashMovement
{
    public const int ReasonMaxLength = 500;

    public int Id { get; private set; }
    public int CashSessionId { get; private set; }

    /// <summary>Quem fez a movimentação.</summary>
    public int UserId { get; private set; }
    public CashMovementType Type { get; private set; }
    public OrderPaymentMethod PaymentMethod { get; private set; }

    /// <summary>Sempre positivo; o tipo define o sinal.</summary>
    public decimal Amount { get; private set; }
    public int? OrderId { get; private set; }
    public int? DevolutionId { get; private set; }
    public string? Reason { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private CashMovement() { }

    internal CashMovement(int cashSessionId, int userId, CashMovementType type, OrderPaymentMethod method, decimal amount,
        int? orderId = null, int? devolutionId = null, string? reason = null)
    {
        this.CashSessionId = cashSessionId;
        this.UserId = userId;
        this.Type = type;
        this.PaymentMethod = method;
        this.Amount = amount;
        this.OrderId = orderId;
        this.DevolutionId = devolutionId;
        this.Reason = reason;
        this.CreatedAt = DateTime.UtcNow;
    }
}
