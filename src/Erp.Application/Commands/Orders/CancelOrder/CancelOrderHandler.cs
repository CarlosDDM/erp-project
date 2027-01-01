using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.Commands.CashSessions;
using Erp.Application.Commands.Users;
using Erp.Application.DTOs.Responses;
using Erp.Application.Interfaces;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Orders.CancelOrder;

public sealed class CancelOrderHandler : IRequestHandler<CancelOrderCommand, Result<OrderResponse>>
{
    private readonly IOrderRepository _repository;
    private readonly IUserRepository _userRepository;
    private readonly ICashSessionRepository _cashSessionRepository;
    private readonly IStockLedger _stockLedger;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CancelOrderHandler> _logger;

    public CancelOrderHandler(
        IOrderRepository repository,
        IUserRepository userRepository,
        ICashSessionRepository cashSessionRepository,
        IStockLedger stockLedger,
        IUnitOfWork unitOfWork,
        ILogger<CancelOrderHandler> logger)
    {
        _repository = repository;
        _userRepository = userRepository;
        _cashSessionRepository = cashSessionRepository;
        _stockLedger = stockLedger;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<OrderResponse>> Handle(CancelOrderCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Cancelando o pedido {OrderId}", command.OrderId);

        var order = await _repository.FindForUpdateAsync(command.OrderId, ct);

        if (order is null)
            return Fail(OrderRules.OrderNotFound(command.OrderId));

        // Só o pedido aprovado baixou estoque e recebeu pagamento.
        var wasSold = order.Status == OrderStatus.Approved;

        var canceled = order.Cancel(command.Reason);

        if (canceled.IsFailure)
            return Fail(canceled);

        var user = await _userRepository.ValidateActiveUserAsync(command.UserId, ct);

        if (user.IsFailure)
            return Fail(user);

        if (wasSold)
        {
            // O estorno sai do caixa de quem está cancelando, que pode não ser o da venda.
            var session = await _cashSessionRepository.FindOpenInCompanyAsync(command.UserId, order.CompanyId, ct);

            if (session.IsFailure)
                return Fail(session);

            var sales = await _cashSessionRepository.SumSalesAsync(session.Value!.Id, ct);
            var refunded = session.Value!.RegisterSaleCancellation(command.UserId, order, sales);

            if (refunded.IsFailure)
                return Fail(refunded);

            var changes = order.OrderItems
                .Select(i => new StockChange(order.CompanyId, i.ProductId, command.UserId,
                    StockMovementType.SaleCancellation, i.Quantity)
                {
                    Order = order,
                    Reason = command.Reason
                })
                .ToList();

            var applied = await _stockLedger.ApplyAsync(changes, ct);

            if (applied.IsFailure)
                return Fail(applied);
        }

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Pedido cancelado com sucesso. Id: {OrderId}", order.Id);

        return await _repository.ReadResponseAsync(order.Id, ct);
    }

    private Result<OrderResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao cancelar pedido: {Error}", result.Error);
        return Result<OrderResponse>.Fail(result.Error, result.ErrorType);
    }
}
