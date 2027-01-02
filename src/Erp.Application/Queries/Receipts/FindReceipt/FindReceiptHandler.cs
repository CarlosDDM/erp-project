using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Receipts.FindReceipt;

public sealed class FindReceiptHandler(ReceiptReader reader)
    : IRequestHandler<FindReceiptQuery, Result<ReceiptResponse>>
{
    public async Task<Result<ReceiptResponse>> Handle(FindReceiptQuery query, CancellationToken ct)
        => await reader.ReadAsync(query.Id, ct) is { } receipt
            ? Result<ReceiptResponse>.Ok(receipt)
            : Result<ReceiptResponse>.Fail("Nota não encontrada.", ErrorType.NotFound);
}
