using System.Text.Json.Serialization;

namespace Erp.Domain.Enums;

/// <summary>Códigos estáveis: os outros serviços e a documentação contam com estes nomes.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum IntegrationErrorCode
{
    PayloadInvalid = 1,
    NoItems = 2,
    ProductNotFound = 3,
    ProductWithoutPrice = 4,
    PriceMismatch = 5,
    InsufficientStock = 6,
    SaleBlocked = 7,
    InvalidQuantity = 8,
    InvalidValue = 9,
    TotalMismatch = 10,
    PaymentNotMapped = 11,
    CurrencyNotSupported = 12,
    StoreUnavailable = 13,
    UserUnavailable = 14,
    ChannelDisabled = 15,
    TemporaryFailure = 16,
    PriceDifference = 17,
    ChangedAfterSale = 18,
    CanceledWithReturns = 19,
    ReactivatedAfterCancel = 20,
    RefundedInChannel = 21,
    QuantityNotMultiple = 22
}
