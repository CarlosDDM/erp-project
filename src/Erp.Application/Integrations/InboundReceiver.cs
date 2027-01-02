using Microsoft.Extensions.Logging;
using Erp.Application.Interfaces;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Inputs;
using Erp.Domain.Interfaces;

namespace Erp.Application.Integrations;

/// <summary>
/// Guarda o que chegou antes de qualquer conferência. O mesmo número do mesmo canal é sempre o mesmo registro,
/// mesmo com duas entregas ao mesmo tempo: o índice único recusa a segunda, que então é aplicada sobre a primeira.
/// </summary>
public sealed class InboundReceiver
{
    private const int Attempts = 10;

    private readonly IInboundOrderRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IInboundSignal _signal;
    private readonly ILogger<InboundReceiver> _logger;

    public InboundReceiver(IInboundOrderRepository repository, IUnitOfWork unitOfWork, IInboundSignal signal,
        ILogger<InboundReceiver> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _signal = signal;
        _logger = logger;
    }

    /// <summary>Devolve o pedido guardado. Só falha se o banco recusar repetidas vezes: aí o canal deve reenviar.</summary>
    public async Task<Result<InboundOrder>> ReceiveAsync(int channelId, IncomingOrder incoming, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            var now = DateTime.UtcNow;
            var order = await _repository.FindByNumberForUpdateAsync(channelId, incoming.Number, ct);

            if (order is null)
            {
                order = InboundOrder.Receive(channelId, incoming, now);
                _repository.Add(order);
            }
            else if (!order.Apply(incoming, now))
            {
                return Result<InboundOrder>.Ok(order);
            }

            var saved = await _unitOfWork.SaveChangesAsync(ct);

            if (saved.IsSuccess)
            {
                _logger.LogInformation("Pedido recebido {InboundOrderId} do canal {ChannelId}: {Status}",
                    order.Id, channelId, order.Status);
                _signal.Wake();
                return Result<InboundOrder>.Ok(order);
            }

            _repository.Reset();

            if (attempt == Attempts)
                return Result<InboundOrder>.Fail(saved.Error, saved.ErrorType);

            await Task.Delay(Random.Shared.Next(5, 25 * attempt), ct);
        }
    }
}
