using Erp.Domain.Enums;

namespace Erp.Domain.ReadModels;

public sealed record OrderSummary(
    int Id,
    int CompanyId,
    string CompanyName,
    int UserId,
    string UserName,
    decimal Amount,
    OrderStatus Status,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    DateTime? PaidAt,
    DateTime? CanceledAt,
    string? CancelReason)
{
    /// <summary>Canal de fora do PDV por onde a venda entrou; nulo é venda do PDV.</summary>
    public string? ChannelName { get; init; }

    /// <summary>Preenchidos só na listagem.</summary>
    public IReadOnlyList<OrderPaymentMethod> PaymentMethods { get; init; } = [];
    public bool HasDevolution { get; init; }
}

public sealed record OrderItemDetail(
    int Id,
    int ProductId,
    string ProductName,
    string? Barcode,
    decimal Quantity,
    decimal UnitPrice,
    decimal Discount,
    int? PackagingId = null,
    string? PackagingName = null,
    int PackageUnits = 1,
    int? SaleMultiple = null);

public sealed record OrderPaymentDetail(int Id, OrderPaymentMethod Method, decimal Amount, decimal ReceivedAmount);

public sealed record OrderDetail(OrderSummary Order, List<OrderItemDetail> Items, List<OrderPaymentDetail> Payments);
