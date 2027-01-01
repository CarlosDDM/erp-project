using Erp.Application.Integrations;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Api.Integrations;

/// <summary>
/// Processa os pedidos recebidos. A fila é o próprio banco: o que não foi concluído continua lá depois de um
/// reinício. Só o serviço Gerencial o executa.
/// </summary>
internal sealed class InboundWorker : BackgroundService
{
    private const int Batch = 50;
    private static readonly TimeSpan Idle = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan Retrying = TimeSpan.FromSeconds(1);

    private readonly IServiceScopeFactory _scopes;
    private readonly InboundSignal _signal;
    private readonly ILogger<InboundWorker> _logger;

    public InboundWorker(IServiceScopeFactory scopes, InboundSignal signal, ILogger<InboundWorker> logger)
    {
        _scopes = scopes;
        _signal = signal;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();

        while (!stoppingToken.IsCancellationRequested)
        {
            var wait = Idle;

            try
            {
                List<int> due;

                await using (var scope = _scopes.CreateAsyncScope())
                    due = await scope.ServiceProvider.GetRequiredService<IInboundOrderRepository>()
                        .ListDueAsync(DateTime.UtcNow, Batch, stoppingToken);

                foreach (var id in due)
                    if (!await ProcessAsync(id, stoppingToken))
                        wait = Retrying;

                if (due.Count == Batch && wait == Idle)
                    continue;

                await _signal.WaitAsync(wait, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                // Banco fora do ar ou desatualizado: nada se perde, é só esperar.
                _logger.LogError(ex, "Não foi possível consultar a fila de pedidos recebidos.");
                await Task.Delay(Idle, stoppingToken);
            }
        }
    }

    private async Task<bool> ProcessAsync(int id, CancellationToken ct)
    {
        string reason;

        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            var result = await scope.ServiceProvider.GetRequiredService<InboundProcessor>().ProcessAsync(id, ct);

            if (result.IsSuccess)
                return true;

            reason = result.Error;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            _logger.LogError(ex, "Erro ao processar o pedido recebido {InboundOrderId}", id);
            reason = "Erro inesperado no processamento. Veja o log do serviço.";
        }

        await using var retry = _scopes.CreateAsyncScope();
        var order = await retry.ServiceProvider.GetRequiredService<IInboundOrderRepository>().FindForUpdateAsync(id, ct);

        // Se outro processo já resolveu, não há o que repetir.
        if (order is { Status: InboundOrderStatus.Received })
        {
            order.ScheduleRetry(reason, DateTime.UtcNow);
            await retry.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(ct);
            _logger.LogWarning("Pedido recebido {InboundOrderId} vai ser tentado de novo: {Reason}", id, reason);
        }

        return false;
    }
}
