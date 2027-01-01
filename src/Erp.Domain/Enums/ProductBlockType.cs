using System.Text.Json.Serialization;

namespace Erp.Domain.Enums;

/// <summary>O que o bloqueio impede. Um não implica o outro.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ProductBlockType
{
    Sale = 1,
    StockEntry = 2
}
