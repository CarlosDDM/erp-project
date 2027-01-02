using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Receipts.SendReceipt;

public sealed class SendReceiptHandler(ReceiptActions actions)
    : IRequestHandler<SendReceiptCommand, Result<ReceiptResponse>>
{
    public Task<Result<ReceiptResponse>> Handle(SendReceiptCommand command, CancellationToken ct)
        => actions.RunAsync(command.Id, command.UserId, command.Version,
            receipt => Task.FromResult(receipt.Send(command.UserId)), ct);
}
