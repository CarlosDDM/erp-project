using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.Commands.Users;
using Erp.Application.Interfaces;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.StockTransfers.ReceiveStockTransfer;

public sealed class ReceiveStockTransferHandler : IRequestHandler<ReceiveStockTransferCommand, Result>
{
    private readonly IStockTransferRepository _repository;
    private readonly IUserRepository _userRepository;
    private readonly IStockLedger _ledger;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<ReceiveStockTransferHandler> _logger;

    public ReceiveStockTransferHandler(
        IStockTransferRepository repository,
        IUserRepository userRepository,
        IStockLedger ledger,
        IUnitOfWork unitOfWork,
        ILogger<ReceiveStockTransferHandler> logger)
    {
        _repository = repository;
        _userRepository = userRepository;
        _ledger = ledger;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(ReceiveStockTransferCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Iniciando receber da transferência {TransferId}", command.Id);

        var transfer = await _repository.FindForUpdateAsync(command.Id, ct);

        if (transfer is null)
            return Fail(Result.Fail($"Transferência {command.Id} não encontrada.", ErrorType.NotFound));

        var changed = transfer.Receive();

        if (changed.IsFailure)
            return Fail(changed);

        var user = await _userRepository.ValidateActiveUserAsync(command.UserId, ct);

        if (user.IsFailure)
            return Fail(user);

        var changes = transfer.Items
            .Select(item => new StockChange(transfer.ToCompanyId, item.ProductId, command.UserId,
                StockMovementType.TransferIn, item.Quantity)
            {
                TransferId = transfer.Id,
                Cost = item.Cost,
                AcquiredAt = item.AcquiredAt
            })
            .ToList();

        var applied = await _ledger.ApplyAsync(changes, ct);

        if (applied.IsFailure)
            return Fail(applied);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Transferência recebida com sucesso. Id: {TransferId}", transfer.Id);

        return Result.Ok();
    }

    private Result Fail(Result result)
    {
        _logger.LogWarning("Falha ao receber transferência: {Error}", result.Error);
        return result;
    }
}
