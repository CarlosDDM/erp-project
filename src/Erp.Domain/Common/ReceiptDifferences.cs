using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Domain.Common;

/// <summary>O que foi contado de um produto, ou de um código não identificado, em uma contagem.</summary>
public sealed record CountedLine(int? ProductId, string? Code, decimal Counted, decimal Damaged, string? Note);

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

public static class ReceiptDifferences
{
    /// <summary>Soma as leituras de uma contagem por produto; código desconhecido fica separado.</summary>
    public static List<CountedLine> Count(IEnumerable<GoodsReceiptRead> reads)
        => reads
            .OrderBy(r => r.CreatedAt)
            .GroupBy(r => (r.ProductId, Code: r.ProductId is null ? r.Code : null))
            .Select(g => new CountedLine(g.Key.ProductId, g.Key.Code, g.Sum(r => r.Units), g.Sum(r => r.Damaged),
                // Vale a última observação escrita; em branco apaga.
                g.LastOrDefault(r => r.Note is not null)?.Note is { Length: > 0 } note ? note : null))
            // Lido e depois retirado não conta, a menos que tenha ficado uma observação.
            .Where(l => l.Counted != 0 || l.Note is not null)
            .ToList();

    public static List<ReceiptLine> Lines(IReadOnlyCollection<GoodsReceiptItem> items,
        IEnumerable<GoodsReceiptRead> reads, IReadOnlyCollection<GoodsReceiptDecision> decisions)
    {
        var expected = items
            .OrderBy(i => i.Position)
            .GroupBy(i => i.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.Units));

        var counted = Count(reads);

        // Código ligado a um produto soma na contagem dele.
        foreach (var link in decisions.Where(d => d.Action == ReceiptDecisionAction.Link))
        {
            var source = counted.FirstOrDefault(c => c.ProductId is null && c.Code == link.Code);

            if (source is null)
                continue;

            counted.Remove(source);
            var target = counted.FirstOrDefault(c => c.ProductId == link.LinkedProductId);

            if (target is null)
                counted.Add(source with { ProductId = link.LinkedProductId, Code = null });
            else
                counted[counted.IndexOf(target)] = target with
                {
                    Counted = target.Counted + source.Counted,
                    Damaged = target.Damaged + source.Damaged,
                    Note = target.Note ?? source.Note
                };
        }

        GoodsReceiptDecision? DecisionFor(int? productId, string? code)
            => decisions.FirstOrDefault(d => d.Action != ReceiptDecisionAction.Link
                && d.ProductId == productId && d.Code == code);

        var lines = expected
            .Select(e =>
            {
                var found = counted.FirstOrDefault(c => c.ProductId == e.Key);
                return new ReceiptLine(e.Key, null, e.Value, found?.Counted ?? 0, found?.Damaged ?? 0, found?.Note,
                    DecisionFor(e.Key, null));
            })
            .ToList();

        lines.AddRange(counted
            .Where(c => c.ProductId is null || !expected.ContainsKey(c.ProductId.Value))
            .Select(c => new ReceiptLine(c.ProductId, c.Code, 0, c.Counted, c.Damaged, c.Note,
                DecisionFor(c.ProductId, c.Code))));

        return lines;
    }
}
