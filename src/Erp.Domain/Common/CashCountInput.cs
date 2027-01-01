using Erp.Domain.Enums;

namespace Erp.Domain.Common;

/// <summary>Valor contado pelo operador para uma forma de pagamento.</summary>
public sealed record CashCountInput(OrderPaymentMethod Method, decimal Amount);
