using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Orders.FindAllOrder;

public sealed class FindAllOrderHandler
    : IRequestHandler<FindAllOrderQuery, Result<OrderListResponse>>
{
    private readonly IOrderRepository _repository;
    private readonly ILogger<FindAllOrderHandler> _logger;

    public FindAllOrderHandler(IOrderRepository repository, ILogger<FindAllOrderHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<OrderListResponse>> Handle(FindAllOrderQuery query, CancellationToken ct)
    {
        _logger.LogInformation("Listando pedidos. Página: {PageNumber}, Tamanho da página: {PageSize}",
            query.Page, query.PageSize);

        // O Npgsql só aceita DateTime em UTC para timestamptz.
        var result = await _repository.ListAllAsync(
            query.Page, query.PageSize, query.CompanyId, query.UserId, query.Status,
            query.From?.UtcDateTime, query.To?.UtcDateTime, query.PaymentMethod, ct);
        var paid = await _repository.SumApprovedAsync(query.CompanyId, query.UserId, query.Status,
            query.From?.UtcDateTime, query.To?.UtcDateTime, query.PaymentMethod, ct);

        var items = result.Items.Select(OrderSummaryResponse.From).ToList();

        return Result<OrderListResponse>.Ok(
            new OrderListResponse(items, result.Page, result.PageSize, result.TotalCount, paid));
    }
}
