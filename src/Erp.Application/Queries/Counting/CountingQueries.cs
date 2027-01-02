using MediatR;
using Erp.Application.Commands.Counting;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Counting;

public sealed record FindAllCountingQuery(int CompanyId) : IRequest<Result<List<CountingNoteResponse>>>;

public sealed record FindCountingQuery(int ReceiptId) : IRequest<Result<CountingResponse>>;

public sealed record SearchCountingProductsQuery(string Search) : IRequest<Result<List<CountingProductResponse>>>;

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

public sealed class FindAllCountingHandler(IGoodsReceiptRepository receipts)
    : IRequestHandler<FindAllCountingQuery, Result<List<CountingNoteResponse>>>
{
    public async Task<Result<List<CountingNoteResponse>>> Handle(FindAllCountingQuery query, CancellationToken ct)
        => Result<List<CountingNoteResponse>>.Ok((await receipts.ListAwaitingCountAsync(query.CompanyId, ct))
            .Select(r => new CountingNoteResponse(r.Id, r.SupplierName, r.Number, r.ArrivedOn, r.SentAt, r.Round > 1,
                r.StartedBy))
            .ToList());
}

public sealed class FindCountingHandler(IGoodsReceiptRepository receipts, ISupplierRepository suppliers,
    IProductRepository products) : IRequestHandler<FindCountingQuery, Result<CountingResponse>>
{
    public async Task<Result<CountingResponse>> Handle(FindCountingQuery query, CancellationToken ct)
    {
        var receipt = await receipts.FindForUpdateAsync(query.ReceiptId, ct);

        if (receipt is null)
            return Result<CountingResponse>.Fail(CountingRules.NotFound, ErrorType.NotFound);

        if (receipt.Status != GoodsReceiptStatus.AwaitingCount)
            return Result<CountingResponse>.Fail(CountingRules.Finished, ErrorType.Conflict);

        var reads = (await receipts.ListReadsAsync(receipt.Id, ct)).Where(r => r.Round == receipt.Round).ToList();
        var ids = reads.Where(r => r.ProductId is not null).Select(r => r.ProductId!.Value).Distinct().ToList();
        var catalog = (await products.ListByIdsIncludingDeletedAsync(ids, ct)).ToDictionary(p => p.Id);
        var items = reads
            .GroupBy(r => (r.ProductId, Code: r.ProductId is null ? r.Code : null))
            .Select(g =>
            {
                var product = g.Key.ProductId is int id ? catalog[id] : null;
                return CountedItems.From(g.Key.ProductId, g.Key.Code, product?.Name, product?.Type, g.ToList());
            })
            .Where(i => i.Counted != 0 || i.Note is not null)
            // O último lido em cima.
            .OrderByDescending(i => i.LastReadAt)
            .ToList();
        var supplier = await suppliers.FirstOrDefaultAsync(receipt.SupplierId, ct);

        return Result<CountingResponse>.Ok(new CountingResponse(receipt.Id, supplier?.Name ?? string.Empty,
            receipt.Number, receipt.Round, items));
    }
}

public sealed class SearchCountingProductsHandler(IProductRepository products)
    : IRequestHandler<SearchCountingProductsQuery, Result<List<CountingProductResponse>>>
{
    private const int MaxResults = 12;

    public async Task<Result<List<CountingProductResponse>>> Handle(SearchCountingProductsQuery query,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query.Search))
            return Result<List<CountingProductResponse>>.Ok([]);

        var page = await products.SearchAsync(1, MaxResults, null, query.Search, null, ct: ct);

        return Result<List<CountingProductResponse>>.Ok(page.Items
            .Select(p => new CountingProductResponse(p.Id, p.Name, p.Brand, p.Barcode, p.Type, p.Packagings
                .Where(k => k.IsActive)
                .Select(k => new CountingPackagingResponse(k.Id, k.Name, k.Units))
                .ToList()))
            .ToList());
    }
}
