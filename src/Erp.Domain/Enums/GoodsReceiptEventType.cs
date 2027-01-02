using System.Text.Json.Serialization;

namespace Erp.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum GoodsReceiptEventType
{
    Created = 1,
    Edited = 2,
    Sent = 3,
    CountFinished = 4,
    RecountRequested = 5,
    DifferenceResolved = 6,
    Completed = 7,
    Canceled = 8,
    Reversed = 9
}
