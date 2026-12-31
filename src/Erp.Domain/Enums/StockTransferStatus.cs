using System.Text.Json.Serialization;

namespace Erp.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]

public enum StockTransferStatus
{
    Pending = 1,
    Sent = 2,
    Received = 3,
    Canceled = 4
}
