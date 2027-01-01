using System.Text.Json.Serialization;

namespace Erp.Domain.Enums;

/// <summary>Níveis da classificação de produtos, do mais amplo ao mais específico.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CategoryLevel
{
    Department = 1,
    Section = 2,
    Category = 3
}
