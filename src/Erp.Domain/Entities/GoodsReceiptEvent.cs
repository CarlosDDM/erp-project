using Erp.Domain.Enums;

namespace Erp.Domain.Entities;

/// <summary>Quem fez o quê na nota, e quando. Nada aqui é alterado depois.</summary>
public sealed class GoodsReceiptEvent
{
    public const int DetailMaxLength = 600;

    public int Id { get; private set; }
    public int ReceiptId { get; private set; }
    public GoodsReceiptEventType Type { get; private set; }
    public int UserId { get; private set; }
    public string? Detail { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private GoodsReceiptEvent() { }

    public GoodsReceiptEvent(GoodsReceiptEventType type, int userId, string? detail = null)
    {
        Type = type;
        UserId = userId;
        Detail = detail is { Length: > DetailMaxLength } ? detail[..DetailMaxLength] : detail;
        CreatedAt = DateTime.UtcNow;
    }
}
