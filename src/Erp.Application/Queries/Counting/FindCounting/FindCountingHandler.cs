using MediatR;
using Erp.Application.Commands.Counting;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Counting.FindCounting;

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
