using System.Text;
using System.Text.RegularExpressions;
using Erp.Api.Common.Responses;
using Erp.Application.Integrations;
using Erp.Application.Interfaces;
using Erp.Domain.Interfaces;

namespace Erp.Api.Integrations;

/// <summary>
/// O endereço que o WooCommerce chama, um por canal. Quem autentica é a assinatura do corpo. Pedido com problema de
/// cadastro responde sucesso e fica com o erro aqui: depois de algumas falhas seguidas o WooCommerce desliga o webhook.
/// </summary>
public static partial class WooCommerceWebhook
{
    private const int BodyLimit = 2 * 1024 * 1024;

    [GeneratedRegex(@"^webhook_id=\d{1,20}$")]
    private static partial Regex Ping();

    public static void MapWooCommerceWebhook(this WebApplication app)
        => app.MapPost("/api/integracao/woocommerce/{publicId}", ReceiveAsync).ExcludeFromDescription();

    private static async Task<IResult> ReceiveAsync(string publicId, HttpContext context, ISalesChannelRepository channels,
        ISecretProtector protector, InboundReceiver receiver, ILoggerFactory loggers, CancellationToken ct)
    {
        var limiter = context.RequestServices.GetRequiredService<ChannelLimiter>();
        var logger = loggers.CreateLogger("Erp.Integracoes.WooCommerce");
        var channel = publicId.Length == 32 ? await channels.FindByPublicIdAsync(publicId, ct) : null;

        if (channel is null)
            return Error(StatusCodes.Status404NotFound, "Endereço não encontrado.");

        var body = await RequestBody.ReadAsync(context.Request, BodyLimit, ct);

        if (body is null)
            return Error(StatusCodes.Status413PayloadTooLarge, "Aviso grande demais.");

        var signature = context.Request.Headers["X-WC-Webhook-Signature"].ToString();

        // O teste que o WooCommerce faz ao ativar o webhook não tem assinatura nem pedido.
        if (signature.Length == 0 && body.Length <= 40 && Ping().IsMatch(Encoding.ASCII.GetString(body)))
            return Results.Ok();

        var secret = channel.ProtectedWebhookSecret is null ? null : protector.Unprotect(channel.ProtectedWebhookSecret);

        if (channel.ProtectedWebhookSecret is not null && secret is null)
            return Error(StatusCodes.Status503ServiceUnavailable, "O segredo deste canal precisa ser informado de novo.");

        if (secret is null || !WooCommerceOrder.IsSignatureValid(body, signature, secret))
        {
            logger.LogWarning("Aviso do WooCommerce com assinatura inválida no canal {ChannelId}", channel.Id);
            return Error(StatusCodes.Status401Unauthorized, "Assinatura inválida.");
        }

        if (!limiter.Allows("webhook", channel.Id))
            return Error(StatusCodes.Status429TooManyRequests, "Muitos avisos deste canal. Espere um minuto.");

        var topic = context.Request.Headers["X-WC-Webhook-Topic"].ToString();

        if (topic is not ("order.created" or "order.updated" or "order.deleted" or "order.restored"))
            return Results.Ok();

        string payload;

        try
        {
            payload = new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(body);
        }
        catch (DecoderFallbackException)
        {
            return Error(StatusCodes.Status400BadRequest, "O corpo não está em UTF-8.");
        }

        var translated = WooCommerceOrder.Translate(topic, payload);

        if (translated.IsFailure)
        {
            logger.LogWarning("Aviso do WooCommerce sem pedido no canal {ChannelId}: {Error}", channel.Id, translated.Error);
            return Error(StatusCodes.Status400BadRequest, translated.Error);
        }

        if (translated.Value is null)
            return Results.Ok();

        // Canal desligado também guarda: o pedido fica parado com o erro, e nada se perde.
        var received = await receiver.ReceiveAsync(channel.Id, translated.Value, ct);

        return received.IsSuccess
            ? Results.Ok()
            : Error(StatusCodes.Status503ServiceUnavailable, "Não foi possível guardar o pedido agora. Envie de novo.");
    }

    private static IResult Error(int status, string message)
        => Results.Json(new ErrorResponse(status, message), statusCode: status);
}
