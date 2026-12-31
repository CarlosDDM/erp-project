using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Orders.FindOrder;

public sealed class FindOrderHandler : IRequestHandler<FindOrderQuery, Result<OrderResponse>>
{
    private readonly IOrderRepository _repository;
    private readonly ILogger<FindOrderHandler> _logger;

    public FindOrderHandler(IOrderRepository repository, ILogger<FindOrderHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<OrderResponse>> Handle(FindOrderQuery query, CancellationToken ct)
    {
        _logger.LogInformation("Buscando pedido {OrderId}", query.Id);

        var order = await _repository.FindDetailAsync(query.Id, ct);

        if (order is null)
        {
            _logger.LogWarning("Pedido {OrderId} não encontrado", query.Id);
            return Result<OrderResponse>.Fail("Pedido não encontrado.", ErrorType.NotFound);
        }

        return Result<OrderResponse>.Ok(OrderResponse.From(order));
    }
}
