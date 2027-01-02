using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Receipts;

public sealed class FindReceiptHandler(ReceiptReader reader)
    : IRequestHandler<FindReceiptQuery, Result<ReceiptResponse>>
{
    public async Task<Result<ReceiptResponse>> Handle(FindReceiptQuery query, CancellationToken ct)
        => await reader.ReadAsync(query.Id, ct) is { } receipt
            ? Result<ReceiptResponse>.Ok(receipt)
            : Result<ReceiptResponse>.Fail("Nota não encontrada.", ErrorType.NotFound);
}

public sealed class FindAllReceiptHandler(IGoodsReceiptRepository receipts)
    : IRequestHandler<FindAllReceiptQuery, Result<PaginationResponse<ReceiptListResponse>>>
{
    public async Task<Result<PaginationResponse<ReceiptListResponse>>> Handle(FindAllReceiptQuery query,
        CancellationToken ct)
    {
        var page = await receipts.ListAsync(query.Page, query.PageSize, query.CompanyId, query.SupplierId, query.Status, ct);
        var items = page.Items
            .Select(r => new ReceiptListResponse(r.Id, r.CompanyId, r.CompanyName, r.SupplierName, r.Number, r.Series,
                r.ArrivedOn, r.CreatedAt, r.Status, r.ItemCount, r.Total))
            .ToList();

        return Result<PaginationResponse<ReceiptListResponse>>.Ok(
            new PaginationResponse<ReceiptListResponse>(items, page.Page, page.PageSize, page.TotalCount));
    }
}
