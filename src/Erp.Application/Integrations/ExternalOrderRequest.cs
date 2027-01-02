using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Inputs;
using Erp.Domain.ValueObjects;

namespace Erp.Application.Integrations;

public sealed record ExternalBuyer(string? Name = null, string? Email = null, string? Phone = null, string? Address = null);

/// <summary>Informe <c>ProductId</c>, <c>Barcode</c> ou <c>Sku</c>; os dois últimos são procurados no código de barras.</summary>
public sealed record ExternalItem(string? Code, int? ProductId, string? Sku, string? Barcode, string? Name,
    decimal Quantity, decimal UnitPrice, decimal Discount = 0);

public sealed record CancelExternalOrderRequest(string? Reason = null);

/// <summary>Um pedido no formato dos outros serviços.</summary>
public sealed record ExternalOrderRequest(
    string? Number,
    ChannelOrderState? Status,
    DateTimeOffset? UpdatedAt = null,
    string? Reference = null,
    string? Currency = null,
    string? PaymentMethod = null,
    decimal Total = 0,
    decimal Shipping = 0,
    decimal Fees = 0,
    ExternalBuyer? Buyer = null,
    List<ExternalItem?>? Items = null)
{
    private const int MaxItems = 500;

    public Result<IncomingOrder> ToIncoming(string payload)
    {
        var number = IncomingText.Clean(Number, InboundOrder.NumberMaxLength + 1);

        if (number is null || number.Length > InboundOrder.NumberMaxLength)
            return Result<IncomingOrder>.Fail($"Informe o número do pedido, com até {InboundOrder.NumberMaxLength} caracteres.");

        if (Status is not ChannelOrderState state || !Enum.IsDefined(state))
            return Result<IncomingOrder>.Fail("Informe a situação: AwaitingPayment, Paid, Canceled ou Refunded.");

        var sent = Items ?? [];
        string? problem = null;
        var items = new List<IncomingItem>();

        if (sent.Count > MaxItems)
            problem = $"O pedido tem mais de {MaxItems} itens.";

        foreach (var (item, index) in sent.Take(MaxItems).Select((item, index) => (item, index + 1)))
        {
            if (item is null)
            {
                problem ??= $"O item {index} veio vazio.";
                continue;
            }

            var quantity = Value(item.Quantity, 3, IncomingText.MaxQuantity, $"a quantidade do item {index}");
            var price = Value(item.UnitPrice, 2, IncomingText.MaxMoney, $"o preço do item {index}");
            var discount = Value(item.Discount, 2, IncomingText.MaxMoney, $"o desconto do item {index}");

            items.Add(new IncomingItem(IncomingText.Clean(item.Code, InboundOrder.CodeMaxLength), item.ProductId,
                IncomingText.Clean(item.Sku, InboundOrder.CodeMaxLength),
                IncomingText.Clean(item.Barcode, InboundOrder.CodeMaxLength),
                IncomingText.Clean(item.Name, InboundOrder.NameMaxLength), quantity, price, discount));
        }

        var total = Value(Total, 2, IncomingText.MaxMoney, "o total");
        var shipping = Value(Shipping, 2, IncomingText.MaxMoney, "o frete");
        var fees = Value(Fees, 2, IncomingText.MaxMoney, "as taxas");
        var contact = string.Join(", ", new[] { Buyer?.Email, Buyer?.Phone }.Where(t => !string.IsNullOrWhiteSpace(t)));

        return Result<IncomingOrder>.Ok(new IncomingOrder(number, state, UpdatedAt?.UtcDateTime, payload,
            IncomingText.Clean(Reference, InboundOrder.NumberMaxLength),
            IncomingText.Clean(Buyer?.Name, InboundOrder.NameMaxLength),
            IncomingText.Clean(contact, InboundOrder.NameMaxLength),
            IncomingText.Clean(Buyer?.Address, InboundOrder.AddressMaxLength),
            IncomingText.Clean(Currency, 3)?.ToUpperInvariant() ?? "BRL",
            IncomingText.Clean(PaymentMethod, InboundOrder.CodeMaxLength),
            total, shipping, fees, items, problem));

        decimal Value(decimal value, int decimals, decimal max, string what)
        {
            if (IncomingText.Fits(value, decimals, max))
                return value;

            problem ??= $"Não foi possível usar {what}: fora do limite ou com casas demais.";
            return 0;
        }
    }
}
