using Erp.Domain.Enums;

namespace Erp.Domain.Common;

/// <summary>Forma de pagamento e valor entregue pelo cliente.</summary>
public sealed record PaymentInput(OrderPaymentMethod Method, decimal Amount);
