using System.Text.Json.Serialization;

namespace Erp.Domain.Enums;

/// <summary>Como o pedido está no canal. A ordem dos números desempata entregas feitas no mesmo segundo.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ChannelOrderState
{
    AwaitingPayment = 1,
    Paid = 2,
    Canceled = 3,
    Refunded = 4
}
