using System.Text.Json.Serialization;

namespace Erp.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OrderPaymentMethod
{
    CreditCard = 1,
    DebitCard = 2,
    Pix = 3,
    Cash = 4
}
