using System.Text.Json.Serialization;

namespace Erp.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CashSessionStatus
{
    Open = 1,
    Closed = 2
}
