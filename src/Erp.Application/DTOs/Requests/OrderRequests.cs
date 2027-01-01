using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Requests;

/// <summary>Informe o produto pelo Id ou pelo código de barras. O preço é sempre definido pelo servidor.</summary>
public sealed record OrderItemRequest(int? ProductId, string? Barcode, decimal Quantity, decimal Discount = 0);

public sealed record CreateOrderRequest(int CompanyId, int UserId, List<OrderItemRequest>? Items = null);

public sealed record UpdateOrderItemRequest(decimal Quantity, decimal Discount = 0);

public sealed record OrderPaymentRequest(OrderPaymentMethod Method, decimal Amount);

public sealed record CheckoutOrderRequest(List<OrderPaymentRequest> Payments);

public sealed record CancelOrderRequest(int UserId, string Reason);

public sealed record FindAllOrderRequest : PagedRequest
{
    public int? CompanyId { get; init; }
    public int? UserId { get; init; }
    public OrderStatus? Status { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
    public OrderPaymentMethod? PaymentMethod { get; init; }
}
