using System.Text.Json.Serialization;

namespace Erp.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]

public enum StockMovementType
{
    Purchase = 1,
    Sale = 2,
    Devolution = 3,
    Adjustment = 4,
    TransferIn = 5,
    TransferOut = 6,
    SaleCancellation = 7,
    /// <summary>Desfaz uma entrada de mercadoria concluída.</summary>
    PurchaseReversal = 8
}
