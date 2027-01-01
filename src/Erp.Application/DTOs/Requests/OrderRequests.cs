using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Requests;

/// <summary>
/// Informe o produto pelo Id ou pelo código de barras (do produto ou de uma embalagem). Numa embalagem, indicada
/// por PackagingId ou pelo código dela, Quantity e ExpectedQuantity contam embalagens. O preço é sempre definido
/// pelo servidor.
/// </summary>
/// <remarks>
/// ExpectedQuantity é opcional e só vale ao incluir em uma venda: quanto do produto (pelo Id) a venda tinha. Se
/// não bater, a inclusão é recusada, para uma gravação repetida depois de uma demora não somar duas vezes.
/// </remarks>
public sealed record OrderItemRequest(int? ProductId, string? Barcode, decimal Quantity, decimal Discount = 0,
    decimal? ExpectedQuantity = null, int? PackagingId = null);

public sealed record CreateOrderRequest(int CompanyId, int UserId, List<OrderItemRequest>? Items = null);

public sealed record UpdateOrderItemRequest(decimal Quantity, decimal Discount = 0);

public sealed record OrderPaymentRequest(OrderPaymentMethod Method, decimal Amount);

/// <remarks>ExpectedTotal é opcional: o total que a tela mostrou. Se a venda mudou, o pagamento é recusado.</remarks>
public sealed record CheckoutOrderRequest(List<OrderPaymentRequest> Payments, decimal? ExpectedTotal = null);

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
