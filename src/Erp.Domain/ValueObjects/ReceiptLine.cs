using Erp.Domain.Entities;

namespace Erp.Domain.ValueObjects;

/// <summary>Um produto da nota ou da contagem, com o que a nota diz e o que foi contado.</summary>
public sealed record ReceiptLine(
    int? ProductId,
    string? Code,
    decimal Expected,
    decimal Counted,
    decimal Damaged,
    string? Note,
    GoodsReceiptDecision? Decision)
{
    /// <summary>Contado e em boas condições: é o que pode entrar no estoque.</summary>
    public decimal Good => Counted - Damaged;

    public bool IsUnidentified => ProductId is null;
    public bool IsExtra => ProductId is not null && Expected == 0;
    public bool Matches => ProductId is not null && Expected > 0 && Damaged == 0 && Counted == Expected;
    public bool NeedsDecision => !Matches;
    public bool IsResolved => Matches || Decision is not null;

    /// <summary>Unidades da nota que não chegaram em condições de uso.</summary>
    public decimal Missing => Math.Max(0, Expected - Good);
}
