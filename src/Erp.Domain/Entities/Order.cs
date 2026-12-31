using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Domain.Entities;

public sealed class Order
{
    public int Id { get; private set; }
    public int CompanyId { get; private set; }
    public int UserId { get; private set; }
    public decimal Amount { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private readonly List<OrderItem> _orderItems = [];
    private readonly List<OrderPayment> _orderPayments = [];
    private readonly List<Devolution> _devolutions = [];

    public IReadOnlyCollection<OrderItem> OrderItems => _orderItems.AsReadOnly();
    public IReadOnlyCollection<OrderPayment> OrderPayments => _orderPayments.AsReadOnly();
    public IReadOnlyCollection<Devolution> Devolutions => _devolutions.AsReadOnly();

    private Order() { }

    private Order(int companyId, int userId, decimal amount, OrderStatus status)
    {
        this.CompanyId = companyId;
        this.UserId = userId;
        this.Amount = amount;
        this.Status = status;
        this.CreatedAt = DateTime.UtcNow;
    }

    public static Result<Order> Create(int companyId, int userId, decimal amount, OrderStatus status)
    {
        if (companyId <= 0)
            return Result<Order>.Fail("O Id da empresa não pode ser zerado ou negativo.");

        if (userId <= 0)
            return Result<Order>.Fail("UserId não pode ser negativo.");

        if (amount < 0)
            return Result<Order>.Fail("Amount precisa ser um valor positivo.");

        if (!Enum.IsDefined<OrderStatus>(status))
            return Result<Order>.Fail($"Esse estado não é valido: {status}");

        return Result<Order>.Ok(new Order(companyId, userId, amount, status));
    }
}
