using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Erp.Api.Common.Responses;
using Erp.Application.Integrations;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Api.Integrations;

/// <summary>
/// Só passa quem manda, no cabeçalho <c>X-Api-Key</c>, a chave de um canal ativo. Roda antes de o corpo ser lido, e
/// o canal encontrado é o único que a chamada enxerga.
/// </summary>
internal sealed class ChannelKeyFilter : IAsyncResourceFilter
{
    public const string Header = "X-Api-Key";
    private const string ItemKey = "erp.canal";

    private readonly ISalesChannelRepository _channels;
    private readonly ChannelLimiter _limiter;

    public ChannelKeyFilter(ISalesChannelRepository channels, ChannelLimiter limiter)
    {
        _channels = channels;
        _limiter = limiter;
    }

    public static SalesChannel Channel(HttpContext context) => (SalesChannel)context.Items[ItemKey]!;

    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var key = context.HttpContext.Request.Headers[Header].ToString();
        var publicId = ChannelKeys.PublicIdOf(key);
        var channel = publicId is null
            ? null
            : await _channels.FindByPublicIdAsync(publicId, context.HttpContext.RequestAborted);

        // A mesma resposta para chave errada, trocada ou de canal desligado.
        if (channel is null || !ChannelKeys.Matches(key, channel.ApiKeyHash) || channel.IsDisabled)
        {
            context.Result = Error(StatusCodes.Status401Unauthorized, $"Informe no cabeçalho {Header} a chave de um canal ativo.");
            return;
        }

        if (!_limiter.Allows("api", channel.Id))
        {
            context.HttpContext.Response.Headers.RetryAfter = "60";
            context.Result = Error(StatusCodes.Status429TooManyRequests, "Muitas chamadas deste canal. Espere um minuto.");
            return;
        }

        context.HttpContext.Items[ItemKey] = channel;
        await next();
    }

    private static ObjectResult Error(int status, string message)
        => new(new ErrorResponse(status, message)) { StatusCode = status };
}
