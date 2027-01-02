using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.Commands.Users;
using Erp.Application.Interfaces;
using Erp.Application.Rules;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.StockTransfers.SendStockTransfer;

public sealed class SendStockTransferHandler : IRequestHandler<SendStockTransferCommand, Result>
{
    private readonly IStockTransferRepository _repository;
    private readonly ICompanyRepository _companyRepository;
    private readonly IUserRepository _userRepository;
    private readonly IStockLedger _ledger;
    private readonly IProductBlockRepository _blockRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<SendStockTransferHandler> _logger;

    public SendStockTransferHandler(
        IStockTransferRepository repository,
        ICompanyRepository companyRepository,
        IUserRepository userRepository,
        IStockLedger ledger,
        IProductBlockRepository blockRepository,
        IUnitOfWork unitOfWork,
        ILogger<SendStockTransferHandler> logger)
    {
        _repository = repository;
        _companyRepository = companyRepository;
        _userRepository = userRepository;
        _ledger = ledger;
        _blockRepository = blockRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(SendStockTransferCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Iniciando enviar da transferência {TransferId}", command.Id);

        var transfer = await _repository.FindForUpdateAsync(command.Id, ct);

        if (transfer is null)
            return Fail(Result.Fail($"Transferência {command.Id} não encontrada.", ErrorType.NotFound));

        var changed = transfer.Send();

        if (changed.IsFailure)
            return Fail(changed);

        var origin = await _companyRepository.ValidateCompanyAsync(transfer.FromCompanyId, ct);

        if (origin.IsFailure)
            return Fail(origin);

        var destination = await _companyRepository.ValidateCompanyAsync(transfer.ToCompanyId, ct);

        if (destination.IsFailure)
            return Fail(destination);

        var user = await _userRepository.ValidateActiveUserAsync(command.UserId, ct);

        if (user.IsFailure)
            return Fail(user);

        var allowed = await _blockRepository.ValidateTransferAllowedAsync(transfer.ToCompanyId,
            transfer.Items.Select(i => i.ProductId), ct);

        if (allowed.IsFailure)
            return Fail(allowed);

        var changes = transfer.Items
            .Select(item => new StockChange(transfer.FromCompanyId, item.ProductId, command.UserId,
                StockMovementType.TransferOut, -item.Quantity)
            {
                TransferId = transfer.Id
            })
            .ToList();

        var applied = await _ledger.ApplyAsync(changes, ct);

        if (applied.IsFailure)
            return Fail(applied);

        transfer.RegisterCosts(await _ledger.FindStocksAsync(transfer.FromCompanyId, transfer.Items.Select(i => i.ProductId), ct));

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Transferência enviada com sucesso. Id: {TransferId}", transfer.Id);

        return Result.Ok();
    }

    private Result Fail(Result result)
    {
        _logger.LogWarning("Falha ao enviar transferência: {Error}", result.Error);
        return result;
    }
}
