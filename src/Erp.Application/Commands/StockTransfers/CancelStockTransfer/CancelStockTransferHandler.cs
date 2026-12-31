using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.StockTransfers.CancelStockTransfer;

public sealed class CancelStockTransferHandler : IRequestHandler<CancelStockTransferCommand, Result>
{
    private readonly IStockTransferRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CancelStockTransferHandler> _logger;

    public CancelStockTransferHandler(
        IStockTransferRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<CancelStockTransferHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(CancelStockTransferCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Cancelando transferência {TransferId}", command.Id);

        var transfer = await _repository.FindForUpdateAsync(command.Id, ct);

        if (transfer is null)
            return Fail(Result.Fail($"Transferência {command.Id} não encontrada.", ErrorType.NotFound));

        var canceled = transfer.Cancel();

        if (canceled.IsFailure)
            return Fail(canceled);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Transferência cancelada com sucesso. Id: {TransferId}", transfer.Id);

        return Result.Ok();
    }

    private Result Fail(Result result)
    {
        _logger.LogWarning("Falha ao cancelar transferência: {Error}", result.Error);
        return result;
    }
}
