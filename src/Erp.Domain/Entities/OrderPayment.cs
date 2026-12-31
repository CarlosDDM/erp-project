using Erp.Domain.Enums;

namespace Erp.Domain.Entities;

public sealed class OrderPayment
{
    public int Id { get; private set; }
    public int OrderId { get; private set; }
    public OrderPaymentMethod PaymentMethod { get; private set; }

    /// <summary>Valor líquido aplicado à venda.</summary>
    public decimal Amount { get; private set; }

    /// <summary>Valor entregue pelo cliente; o troco é a diferença para <see cref="Amount"/>.</summary>
    public decimal ReceivedAmount { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public decimal Change => this.ReceivedAmount - this.Amount;

    private OrderPayment() { }

    internal OrderPayment(int orderId, OrderPaymentMethod method, decimal amount, decimal receivedAmount)
    {
        this.OrderId = orderId;
        this.PaymentMethod = method;
        this.Amount = amount;
        this.ReceivedAmount = receivedAmount;
        this.CreatedAt = DateTime.UtcNow;
    }
}
