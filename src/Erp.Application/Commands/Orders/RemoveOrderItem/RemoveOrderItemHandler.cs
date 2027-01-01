using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Orders.RemoveOrderItem;

public sealed class RemoveOrderItemHandler : IRequestHandler<RemoveOrderItemCommand, Result<OrderResponse>>
{
    private readonly IOrderRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<RemoveOrderItemHandler> _logger;

    public RemoveOrderItemHandler(
        IOrderRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<RemoveOrderItemHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<OrderResponse>> Handle(RemoveOrderItemCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Retirando o produto {ProductId} do pedido {OrderId}", command.ProductId, command.OrderId);

        var order = await _repository.FindForUpdateAsync(command.OrderId, ct);

        if (order is null)
            return Fail(OrderRules.OrderNotFound(command.OrderId));

        var removed = order.RemoveItem(command.ProductId, command.PackagingId);

        if (removed.IsFailure)
            return Fail(removed);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        return await _repository.ReadResponseAsync(order.Id, ct);
    }

    private Result<OrderResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao retirar item do pedido: {Error}", result.Error);
        return Result<OrderResponse>.Fail(result.Error, result.ErrorType);
    }
}
