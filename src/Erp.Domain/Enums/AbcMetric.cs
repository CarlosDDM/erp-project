using System.Text.Json.Serialization;

namespace Erp.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AbcMetric
{
    Revenue = 1,
    Profit = 2,
    Quantity = 3
}
