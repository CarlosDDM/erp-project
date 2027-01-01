using System.Text.Json.Serialization;

namespace Erp.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum InventoryGroupBy
{
    Product = 1,
    Category = 2,
    Section = 3,
    Department = 4,
    Brand = 5,
    Company = 6
}
