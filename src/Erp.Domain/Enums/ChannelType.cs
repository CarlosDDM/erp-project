using System.Text.Json.Serialization;

namespace Erp.Domain.Enums;

/// <summary>De onde vêm os pedidos de um canal.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ChannelType
{
    Ecommerce = 1,
    SalesForce = 2
}
