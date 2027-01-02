using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Receipts.CancelReceipt;

public sealed class CancelReceiptHandler(ReceiptActions actions)
    : IRequestHandler<CancelReceiptCommand, Result<ReceiptResponse>>
{
    public Task<Result<ReceiptResponse>> Handle(CancelReceiptCommand command, CancellationToken ct)
        => actions.RunAsync(command.Id, command.UserId, null,
            receipt => Task.FromResult(receipt.Cancel(command.UserId, command.Reason)), ct);
}
