using MediatR;
using Erp.Application.Commands.Users;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.Rules;

namespace Erp.Application.Commands.Counting.FinishCounting;

public sealed class FinishCountingHandler(IGoodsReceiptRepository receipts, IUserRepository users,
    IUnitOfWork unitOfWork) : IRequestHandler<FinishCountingCommand, Result>
{
    public Task<Result> Handle(FinishCountingCommand command, CancellationToken ct)
        => receipts.WithLockAsync(command.ReceiptId, () => FinishAsync(command, ct), ct);

    private async Task<Result> FinishAsync(FinishCountingCommand command, CancellationToken ct)
    {
        var receipt = await receipts.FindForUpdateAsync(command.ReceiptId, ct);

        if (receipt is null)
            return Result.Fail(CountingRules.NotFound, ErrorType.NotFound);

        // O mesmo pedido de novo, depois de uma resposta que não chegou.
        if (receipt.Round == command.Round && receipt.Status is GoodsReceiptStatus.Counted
            or GoodsReceiptStatus.Divergent or GoodsReceiptStatus.Completed)
            return Result.Ok();

        if (receipt.Status != GoodsReceiptStatus.AwaitingCount)
            return Result.Fail(CountingRules.Finished, ErrorType.Conflict);

        if (receipt.Round != command.Round)
            return Result.Fail(CountingRules.Restarted, ErrorType.Conflict);

        var user = await users.ValidateActiveUserAsync(command.UserId, ct);

        if (user.IsFailure)
            return user;

        var reads = (await receipts.ListReadsAsync(receipt.Id, ct)).Where(r => r.Round == receipt.Round);
        var divergent = ReceiptDifferences.Lines(receipt.Items.ToList(), reads, receipt.CurrentDecisions)
            .Any(l => l.NeedsDecision);
        var finished = receipt.FinishCount(command.UserId, divergent);

        return finished.IsFailure ? finished : await unitOfWork.SaveChangesAsync(ct);
    }
}
