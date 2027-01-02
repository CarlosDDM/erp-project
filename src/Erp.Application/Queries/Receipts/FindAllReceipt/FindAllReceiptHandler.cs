using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Receipts.FindAllReceipt;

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
