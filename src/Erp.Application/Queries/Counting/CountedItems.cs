using Erp.Application.DTOs.Responses;
using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Application.Queries.Counting;

internal static class CountedItems
{
    public static CountedItemResponse From(int? productId, string? code, string? name, ProductType? type,
        IReadOnlyCollection<GoodsReceiptRead> reads)
    {
        var last = reads.Where(r => r.Units != 0).MaxBy(r => r.CreatedAt);

        return new CountedItemResponse(
            productId,
            productId is null ? code : null,
            name ?? "Item não identificado",
            type,
            reads.Sum(r => r.Units),
            reads.Sum(r => r.Damaged),
            reads.Where(r => r.Note is not null).MaxBy(r => r.CreatedAt)?.Note is { Length: > 0 } note ? note : null,
            reads.Count > 0 ? reads.Max(r => r.CreatedAt) : DateTime.UtcNow,
            last?.PackagingName,
            last?.PackageUnits ?? 1,
            last?.Units ?? 0);
    }
}
