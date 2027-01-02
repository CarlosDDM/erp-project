using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Inputs;
using Erp.Domain.ValueObjects;

namespace Erp.Application.Integrations;

/// <summary>Traduz o aviso de pedido do WooCommerce (webhook, API v3) para a entrada comum.</summary>
public static class WooCommerceOrder
{
    /// <summary>
    /// base64(HMAC-SHA256(corpo, segredo)) sobre os bytes recebidos, comparado em tempo constante.
    /// </summary>
    public static bool IsSignatureValid(ReadOnlySpan<byte> body, string? signature, string secret)
    {
        var received = new byte[64];

        return signature is not null
            && Convert.TryFromBase64String(signature.Trim(), received, out var length)
            && CryptographicOperations.FixedTimeEquals(received.AsSpan(0, length),
                HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body));
    }

    /// <summary>
    /// Nulo quando o aviso não é um pedido de verdade, como um rascunho de carrinho. Falha só quando não há como
    /// saber qual é o pedido: o que der para identificar é guardado, com o problema anotado.
    /// </summary>
    public static Result<IncomingOrder?> Translate(string topic, string payload)
    {
        JsonDocument document;

        try
        {
            document = JsonDocument.Parse(payload);
        }
        catch (JsonException)
        {
            return Result<IncomingOrder?>.Fail("O corpo não é um JSON válido.");
        }

        using (document)
        {
            var root = document.RootElement;
            var id = root.ValueKind == JsonValueKind.Object ? Text(root, "id") : null;

            if (id is null || !long.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number <= 0)
                return Result<IncomingOrder?>.Fail("O aviso não traz o número do pedido.");

            if (topic == "order.deleted")
                return Result<IncomingOrder?>.Ok(
                    new IncomingOrder(id, ChannelOrderState.Canceled, null, payload) { OnlyState = true });

            var status = Text(root, "status")?.ToLowerInvariant();

            if (status is "checkout-draft" or "auto-draft")
                return Result<IncomingOrder?>.Ok(null);

            var order = Read(root, id, status, payload);

            return Result<IncomingOrder?>.Ok(order with { Restored = topic == "order.restored" });
        }
    }

    private static IncomingOrder Read(JsonElement root, string id, string? status, string payload)
    {
        string? problem = null;

        var state = status switch
        {
            "processing" or "completed" => ChannelOrderState.Paid,
            "pending" or "on-hold" => ChannelOrderState.AwaitingPayment,
            "cancelled" or "failed" or "trash" => ChannelOrderState.Canceled,
            "refunded" => ChannelOrderState.Refunded,
            // Situações criadas por plugins: pago se o WooCommerce registrou o pagamento.
            _ => Text(root, "date_paid_gmt") is null ? ChannelOrderState.AwaitingPayment : ChannelOrderState.Paid
        };

        var lines = new List<(JsonElement Line, decimal Quantity, decimal Gross, decimal Net)>();

        foreach (var line in Array(root, "line_items").Take(500))
        {
            var quantity = Number(line, "quantity");
            var net = Number(line, "total") + Number(line, "total_tax");
            var gross = Text(line, "subtotal") is null ? net : Number(line, "subtotal") + Number(line, "subtotal_tax");

            if (quantity <= 0 || !IncomingText.Fits(quantity, 3, IncomingText.MaxQuantity)
                || !IncomingText.Fits(net, 2, IncomingText.MaxMoney) || !IncomingText.Fits(gross, 2, IncomingText.MaxMoney)
                || net < 0)
            {
                problem ??= "Há um item com quantidade ou valor que não dá para usar.";
                quantity = 1;
                net = gross = 0;
            }

            lines.Add((line, quantity, Math.Max(gross, net), net));
        }

        // Taxa negativa é desconto dado no total: é repartida entre os itens, para o valor da venda não passar do pago.
        var fees = Array(root, "fee_lines").Select(f => Number(f, "total") + Number(f, "total_tax")).ToList();
        var discount = -fees.Where(f => f < 0).Sum();
        var netTotal = lines.Sum(l => l.Net);

        if (discount > netTotal || !IncomingText.Fits(discount, 2, IncomingText.MaxMoney))
        {
            problem ??= "O desconto em taxas é maior que os itens.";
            discount = 0;
        }

        var items = new List<IncomingItem>();
        var remaining = discount;

        for (var i = 0; i < lines.Count; i++)
        {
            var (line, quantity, gross, net) = lines[i];
            var share = i == lines.Count - 1 || netTotal == 0
                ? remaining
                : Math.Min(remaining, decimal.Round(discount * net / netTotal, 2, MidpointRounding.AwayFromZero));
            remaining -= share;

            // Preço unitário com 2 casas, para cima; o que sobrar vira desconto e o total da linha fica exato.
            var unitPrice = Math.Ceiling(gross / quantity * 100) / 100;
            var lineDiscount = decimal.Round(quantity * unitPrice, 2, MidpointRounding.AwayFromZero) - net + share;
            var variation = Text(line, "variation_id");

            items.Add(new IncomingItem(
                Clean(variation is null or "0" ? Text(line, "product_id") : variation, InboundOrder.CodeMaxLength),
                null,
                Clean(Text(line, "sku"), InboundOrder.CodeMaxLength),
                Clean(Text(line, "global_unique_id"), InboundOrder.CodeMaxLength),
                Clean(Text(line, "name"), InboundOrder.NameMaxLength),
                quantity, unitPrice, lineDiscount));
        }

        var billing = Object(root, "billing");
        var shipping = Object(root, "shipping");
        var reference = Clean(Text(root, "number"), InboundOrder.NumberMaxLength);

        return new IncomingOrder(
            id,
            state,
            Date(root, "date_modified_gmt"),
            payload,
            reference == id ? null : reference,
            Clean(Join(" ", Text(billing, "first_name"), Text(billing, "last_name")), InboundOrder.NameMaxLength),
            Clean(Join(", ", Text(billing, "email"), Text(billing, "phone")), InboundOrder.NameMaxLength),
            Clean(Address(shipping) ?? Address(billing), InboundOrder.AddressMaxLength),
            Clean(Text(root, "currency"), 3)?.ToUpperInvariant() ?? "BRL",
            Clean(Text(root, "payment_method"), InboundOrder.CodeMaxLength),
            Money("total", Number(root, "total")),
            Money("frete", Number(root, "shipping_total") + Number(root, "shipping_tax")),
            Money("taxas", fees.Where(f => f > 0).Sum()),
            items,
            problem,
            Array(root, "refunds").Any() ? "Há reembolso no canal para este pedido. Confira a venda." : null);

        decimal Money(string what, decimal value)
        {
            if (IncomingText.Fits(value, 2, IncomingText.MaxMoney))
                return value;

            problem ??= $"Não foi possível usar o valor de {what}.";
            return 0;
        }
    }

    private static string? Address(JsonElement address) => Text(address, "address_1") is null
        ? null
        : Join(", ", Text(address, "address_1"), Text(address, "address_2"), Text(address, "city"), Text(address, "state"),
            Text(address, "postcode"));

    private static string? Join(string separator, params string?[] parts)
        => string.Join(separator, parts.Where(p => p is not null)) is { Length: > 0 } joined ? joined : null;

    private static string? Clean(string? text, int length) => IncomingText.Clean(text, length);

    private static JsonElement Object(JsonElement parent, string name)
        => parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out var value)
            && value.ValueKind == JsonValueKind.Object ? value : default;

    private static IEnumerable<JsonElement> Array(JsonElement parent, string name)
        => parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object)
            : [];

    /// <summary>Texto ou número, como o WooCommerce mandar; ausente e vazio são nulos.</summary>
    private static string? Text(JsonElement parent, string name)
        => parent.ValueKind != JsonValueKind.Object || !parent.TryGetProperty(name, out var value)
            ? null
            : value.ValueKind switch
            {
                JsonValueKind.String => value.GetString() is { Length: > 0 } text ? text : null,
                JsonValueKind.Number => value.GetRawText(),
                _ => null
            };

    /// <summary>Dinheiro vem como texto com ponto; alguns campos vêm como número, às vezes com muitas casas.</summary>
    private static decimal Number(JsonElement parent, string name)
        => decimal.TryParse(Text(parent, name), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            // Limitado para somas não estourarem; acima do que as colunas guardam, é recusado do mesmo jeito.
            ? Math.Clamp(value, -1_000_000_000_000m, 1_000_000_000_000m)
            : 0;

    private static DateTime? Date(JsonElement parent, string name)
        => DateTime.TryParse(Text(parent, name), CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var value) ? value : null;
}
