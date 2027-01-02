using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Counting.FindAllCounting;

public sealed class FindAllCountingHandler(IGoodsReceiptRepository receipts)
    : IRequestHandler<FindAllCountingQuery, Result<List<CountingNoteResponse>>>
{
    public async Task<Result<List<CountingNoteResponse>>> Handle(FindAllCountingQuery query, CancellationToken ct)
        => Result<List<CountingNoteResponse>>.Ok((await receipts.ListAwaitingCountAsync(query.CompanyId, ct))
            .Select(r => new CountingNoteResponse(r.Id, r.SupplierName, r.Number, r.ArrivedOn, r.SentAt, r.Round > 1,
                r.StartedBy))
            .ToList());
}
