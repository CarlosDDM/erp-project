namespace Erp.Domain.Entities;

/// <summary>
/// Uma leitura da conferência. Só se acrescenta: o contado é a soma, então duas pessoas contando juntas não
/// apagam o que a outra fez. O Id vem do aparelho, e a mesma leitura enviada de novo não soma outra vez.
/// </summary>
public sealed class GoodsReceiptRead
{
    public const int CodeMaxLength = 30;

    public Guid Id { get; private set; }
    public int ReceiptId { get; private set; }

    /// <summary>Qual contagem: recontar começa outra e guarda a anterior.</summary>
    public int Round { get; private set; }

    public int? ProductId { get; private set; }

    /// <summary>O código lido; identifica o item quando o produto é desconhecido.</summary>
    public string? Code { get; private set; }

    public string? PackagingName { get; private set; }
    public int PackageUnits { get; private set; } = 1;

    /// <summary>Unidades somadas; negativo retira.</summary>
    public decimal Units { get; private set; }

    public decimal Damaged { get; private set; }

    /// <summary>Nulo não muda a observação; vazio apaga.</summary>
    public string? Note { get; private set; }

    public int UserId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private GoodsReceiptRead() { }

    public GoodsReceiptRead(Guid id, int receiptId, int round, int? productId, string? code, decimal units,
        decimal damaged, string? note, int userId, string? packagingName = null, int packageUnits = 1)
    {
        Id = id;
        ReceiptId = receiptId;
        Round = round;
        ProductId = productId;
        Code = code;
        Units = units;
        Damaged = damaged;
        Note = note?.Trim();
        UserId = userId;
        PackagingName = packagingName;
        PackageUnits = packageUnits;
        CreatedAt = DateTime.UtcNow;
    }
}
