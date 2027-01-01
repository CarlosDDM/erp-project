using System.Threading.RateLimiting;

namespace Erp.Api.Integrations;

/// <summary>Limite de chamadas por canal em cada minuto.</summary>
internal sealed class ChannelLimiter : IDisposable
{
    private readonly PartitionedRateLimiter<(string Kind, int ChannelId)> _limiter;

    public ChannelLimiter(IConfiguration configuration)
    {
        var api = configuration.GetValue("Integrations:RequestsPerMinute", 300);

        // O WooCommerce conta uma recusa como falha de entrega, e uma edição em massa manda muitos avisos juntos.
        var webhook = configuration.GetValue("Integrations:WebhookRequestsPerMinute", 1200);

        _limiter = PartitionedRateLimiter.Create<(string Kind, int ChannelId), (string, int)>(key =>
            RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = key.Kind == "webhook" ? webhook : api,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
    }

    public bool Allows(string kind, int channelId)
    {
        using var lease = _limiter.AttemptAcquire((kind, channelId));
        return lease.IsAcquired;
    }

    public void Dispose() => _limiter.Dispose();
}
