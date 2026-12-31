using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Orders.UpdateOrderItem;

public sealed class UpdateOrderItemHandler : IRequestHandler<UpdateOrderItemCommand, Result<OrderResponse>>
{
    private readonly IOrderRepository _repository;
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<UpdateOrderItemHandler> _logger;

    public UpdateOrderItemHandler(
        IOrderRepository repository,
        IProductRepository productRepository,
        IUnitOfWork unitOfWork,
        ILogger<UpdateOrderItemHandler> logger)
    {
        _repository = repository;
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<OrderResponse>> Handle(UpdateOrderItemCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Alterando o produto {ProductId} no pedido {OrderId}", command.ProductId, command.OrderId);

        var order = await _repository.FindForUpdateAsync(command.OrderId, ct);

        if (order is null)
            return Fail(OrderRules.OrderNotFound(command.OrderId));

        var updated = order.UpdateItem(command.ProductId, command.Quantity, command.Discount);

        if (updated.IsFailure)
            return Fail(updated);

        var product = (await _productRepository.ListByIdsAsync([command.ProductId], ct))
            .FirstOrDefault(p => p.Id == command.ProductId);

        if (product is null)
            return Fail(OrderRules.ProductNotFound(command.ProductId));

        var quantity = product.ValidateQuantity(command.Quantity);

        if (quantity.IsFailure)
            return Fail(quantity);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        return await _repository.ReadResponseAsync(order.Id, ct);
    }

    private Result<OrderResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao alterar item do pedido: {Error}", result.Error);
        return Result<OrderResponse>.Fail(result.Error, result.ErrorType);
    }
}
