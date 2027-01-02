using Erp.Domain.Enums;

namespace Erp.Domain.Entities;

/// <summary>O que o Gerencial resolveu sobre uma diferença.</summary>
public sealed class GoodsReceiptDecision
{
    public int Id { get; private set; }
    public int ReceiptId { get; private set; }
    public int Round { get; private set; }
    public int? ProductId { get; private set; }
    public string? Code { get; private set; }
    public ReceiptDecisionAction Action { get; private set; }
    public string? Reason { get; private set; }

    /// <summary>Custo por unidade do que não está na nota (sobra ou item de fora); nulo mantém o custo médio.</summary>
    public decimal? UnitCost { get; private set; }

    public int? LinkedProductId { get; private set; }
    public int UserId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private GoodsReceiptDecision() { }

    public GoodsReceiptDecision(int? productId, string? code, ReceiptDecisionAction action, string? reason,
        decimal? unitCost, int? linkedProductId, int userId, int round)
    {
        ProductId = productId;
        Code = code;
        Action = action;
        Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        UnitCost = unitCost;
        LinkedProductId = linkedProductId;
        UserId = userId;
        Round = round;
        CreatedAt = DateTime.UtcNow;
    }
}
