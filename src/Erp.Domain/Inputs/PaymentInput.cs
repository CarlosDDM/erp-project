using Erp.Domain.Enums;

namespace Erp.Domain.Inputs;

/// <summary>Forma de pagamento e valor entregue pelo cliente.</summary>
public sealed record PaymentInput(OrderPaymentMethod Method, decimal Amount);
