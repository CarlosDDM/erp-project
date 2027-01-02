using Microsoft.Extensions.Logging;
using Erp.Application.Commands.Users;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Receipts;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Receipts;

/// <summary>O que todas as ações sobre uma nota já lançada fazem antes e depois.</summary>
public sealed class ReceiptActions(IGoodsReceiptRepository receipts, IUserRepository users, IUnitOfWork unitOfWork,
    ReceiptReader reader, ILogger<ReceiptActions> logger)
{
    private const string Stale = "Outra pessoa alterou esta nota. Confira como ela ficou antes de repetir.";

    /// <param name="id">A nota.</param>
    /// <param name="userId">Quem está fazendo.</param>
    /// <param name="version">A versão que a tela leu; nulo quando a ação vale sobre qualquer uma.</param>
    /// <param name="action">A mudança na nota.</param>
    /// <param name="ct">Cancelamento.</param>
    /// <remarks>Com a nota travada: um segundo pedido espera o primeiro e encontra a nota já mudada.</remarks>
    public Task<Result<ReceiptResponse>> RunAsync(int id, int userId, uint? version,
        Func<GoodsReceipt, Task<Result>> action, CancellationToken ct)
        => receipts.WithLockAsync(id, () => ApplyAsync(id, userId, version, action, ct), ct);

    private async Task<Result<ReceiptResponse>> ApplyAsync(int id, int userId, uint? version,
        Func<GoodsReceipt, Task<Result>> action, CancellationToken ct)
    {
        var receipt = await receipts.FindForUpdateAsync(id, ct);

        if (receipt is null)
            return Fail(Result.Fail("Nota não encontrada.", ErrorType.NotFound));

        var user = await users.ValidateActiveUserAsync(userId, ct);

        if (user.IsFailure)
            return Fail(user);

        if (version is uint seen && seen != receipts.VersionOf(receipt))
            return Fail(Result.Fail(Stale, ErrorType.Conflict));

        var done = await action(receipt);

        if (done.IsFailure)
            return Fail(done);

        var saved = await unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        return Result<ReceiptResponse>.Ok(await reader.ReadAsync(receipt, ct));
    }

    private Result<ReceiptResponse> Fail(Result result)
    {
        logger.LogWarning("Ação na nota recusada: {Error}", result.Error);
        return Result<ReceiptResponse>.Fail(result.Error, result.ErrorType);
    }
}
