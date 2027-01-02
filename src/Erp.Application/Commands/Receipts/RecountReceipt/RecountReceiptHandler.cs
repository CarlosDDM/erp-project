using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Receipts.RecountReceipt;

public sealed class RecountReceiptHandler(ReceiptActions actions)
    : IRequestHandler<RecountReceiptCommand, Result<ReceiptResponse>>
{
    public Task<Result<ReceiptResponse>> Handle(RecountReceiptCommand command, CancellationToken ct)
        => actions.RunAsync(command.Id, command.UserId, command.Version,
            receipt => Task.FromResult(receipt.Recount(command.UserId)), ct);
}
