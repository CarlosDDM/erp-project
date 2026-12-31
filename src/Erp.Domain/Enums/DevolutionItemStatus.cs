using System.Text.Json.Serialization;

namespace Erp.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum DevolutionItemStatus
{
    Pending = 1,
    Canceled = 2,
    Approved = 3
}
