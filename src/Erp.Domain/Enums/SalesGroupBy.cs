using System.Text.Json.Serialization;

namespace Erp.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SalesGroupBy
{
    Product = 1,
    Category = 2,
    Section = 3,
    Department = 4,
    Brand = 5,
    Company = 6,
    User = 7,
    Day = 8,
    Month = 9
}
