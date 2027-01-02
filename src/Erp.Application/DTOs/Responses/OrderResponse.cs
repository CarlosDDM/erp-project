using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.ReadModels;

namespace Erp.Application.DTOs.Responses;

public sealed record OrderItemResponse(
    int Id,
    int ProductId,
    string ProductName,
    string? Barcode,
    decimal Quantity,
    decimal UnitPrice,
    decimal Discount,
    decimal Total,
    // Numa linha de embalagem, Quantity continua em unidades e UnitPrice é o preço de cada embalagem:
    // a quantidade de embalagens é Quantity / PackageUnits.
    int? PackagingId,
    string? PackagingName,
    int PackageUnits,
    // O múltiplo de venda do produto hoje, para a tela avisar antes de receber.
    int? SaleMultiple);

/// <summary>Amount é o líquido aplicado à venda e ReceivedAmount o valor entregue.</summary>
public sealed record OrderPaymentResponse(int Id, OrderPaymentMethod Method, decimal Amount, decimal ReceivedAmount, decimal Change);

public sealed record OrderResponse(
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
    string? CancelReason,
    decimal Change,
    List<OrderItemResponse> Items,
    List<OrderPaymentResponse> Payments,
    string? ChannelName)
{
    public static OrderResponse From(OrderDetail detail)
    {
        var order = detail.Order;

        var items = detail.Items
            .Select(i => new OrderItemResponse(i.Id, i.ProductId, i.ProductName, i.Barcode, i.Quantity, i.UnitPrice,
                i.Discount, OrderItem.CalculateTotal(i.Quantity / i.PackageUnits, i.UnitPrice, i.Discount),
                i.PackagingId, i.PackagingName, i.PackageUnits, i.SaleMultiple))
            .ToList();

        var payments = detail.Payments
            .Select(p => new OrderPaymentResponse(p.Id, p.Method, p.Amount, p.ReceivedAmount, p.ReceivedAmount - p.Amount))
            .ToList();

        return new OrderResponse(order.Id, order.CompanyId, order.CompanyName, order.UserId, order.UserName, order.Amount,
            order.Status, order.CreatedAt, order.UpdatedAt, order.PaidAt, order.CanceledAt, order.CancelReason,
            payments.Sum(p => p.Change), items, payments, order.ChannelName);
    }
}

public sealed record OrderSummaryResponse(
    int Id,
    int CompanyId,
    string CompanyName,
    int UserId,
    string UserName,
    decimal Amount,
    OrderStatus Status,
    DateTime CreatedAt,
    DateTime? PaidAt,
    DateTime? CanceledAt,
    IReadOnlyList<OrderPaymentMethod> PaymentMethods,
    bool HasDevolution,
    string? ChannelName)
{
    public static OrderSummaryResponse From(OrderSummary order) => new(order.Id, order.CompanyId, order.CompanyName,
        order.UserId, order.UserName, order.Amount, order.Status, order.CreatedAt, order.PaidAt, order.CanceledAt,
        order.PaymentMethods, order.HasDevolution, order.ChannelName);
}

/// <summary>A página de vendas com a soma das pagas em todo o filtro, e não só na página.</summary>
public sealed record OrderListResponse(
    List<OrderSummaryResponse> Items,
    int Page,
    int PageSize,
    int TotalCount,
    decimal PaidAmount);
