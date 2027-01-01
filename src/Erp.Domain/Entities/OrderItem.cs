using Erp.Domain.Common;

namespace Erp.Domain.Entities;

public sealed class OrderItem
{
    public const decimal MaxQuantity = 999_999_999m;

    public int Id { get; private set; }
    public int OrderId { get; private set; }
    public int ProductId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal Discount { get; private set; }

    /// <summary>Custos médios no momento da venda; nulos se o produto não tinha custo.</summary>
    public decimal? UnitRealCost { get; private set; }
    public decimal? UnitNetCost { get; private set; }

    public DateTime CreatedAt { get; private set; }

    /// <summary>Calculado; não é gravado.</summary>
    public decimal Total => CalculateTotal(this.Quantity, this.UnitPrice, this.Discount);

    private readonly List<DevolutionItem> _devolutionItems = [];
    public IReadOnlyCollection<DevolutionItem> DevolutionItems => _devolutionItems.AsReadOnly();

    private OrderItem() { }

    private OrderItem(int orderId, int productId, decimal quantity, decimal unitPrice, decimal discount)
    {
        this.OrderId = orderId;
        this.ProductId = productId;
        this.Quantity = quantity;
        this.UnitPrice = unitPrice;
        this.Discount = discount;
        this.CreatedAt = DateTime.UtcNow;
    }

    public static Result<OrderItem> Create(int orderId, int productId, decimal quantity, decimal unitPrice, decimal discount)
    {
        if (orderId <= 0)
            return Result<OrderItem>.Fail("OrderId não pode ser negativo ou menor que zero");

        return CreateLine(orderId, productId, quantity, unitPrice, discount);
    }

    /// <summary>Usado pelo pedido, que pode ainda não ter Id (o EF preenche a chave ao gravar).</summary>
    internal static Result<OrderItem> CreateLine(int orderId, int productId, decimal quantity, decimal unitPrice, decimal discount)
    {
        if (productId <= 0)
            return Result<OrderItem>.Fail("ProductId não pode ser negativo ou menor que zero");

        var line = ValidateLine(quantity, unitPrice, discount);

        if (line.IsFailure)
            return Result<OrderItem>.Fail(line.Error, line.ErrorType);

        return Result<OrderItem>.Ok(new OrderItem(orderId, productId, quantity, unitPrice, discount));
    }

    internal void RegisterCost(StockCost? cost)
    {
        this.UnitRealCost = cost?.Real;
        this.UnitNetCost = cost?.Net;
    }

    internal void Change(decimal quantity, decimal discount)
    {
        this.Quantity = quantity;
        this.Discount = discount;
    }

    public static decimal CalculateTotal(decimal quantity, decimal unitPrice, decimal discount)
        => Gross(quantity, unitPrice) - discount;

    internal static Result ValidateValues(decimal quantity, decimal discount)
    {
        if (quantity <= 0)
            return Result.Fail("Quantity precisa ser um valor positivo.");

        if (quantity > MaxQuantity)
            return Result.Fail("A quantidade está fora do limite permitido.");

        if (decimal.Round(quantity, 3) != quantity)
            return Result.Fail("Quantity deve ter no máximo 3 casas decimais.");

        if (discount < 0)
            return Result.Fail("Discount precisa ser um valor positivo.");

        if (decimal.Round(discount, 2) != discount)
            return Result.Fail("Discount deve ter no máximo 2 casas decimais.");

        return Result.Ok();
    }

    internal static Result ValidateLine(decimal quantity, decimal unitPrice, decimal discount)
    {
        var values = ValidateValues(quantity, discount);

        if (values.IsFailure)
            return values;

        if (unitPrice < 0)
            return Result.Fail("UnitPrice precisa ser um valor positivo.");

        if (unitPrice > Order.MaxAmount || quantity * unitPrice > Order.MaxAmount)
            return Result.Fail("O valor do item está fora do limite permitido.");

        if (discount > Gross(quantity, unitPrice))
            return Result.Fail("O desconto não pode ser maior que o valor do item.");

        return Result.Ok();
    }

    private static decimal Gross(decimal quantity, decimal unitPrice)
        => decimal.Round(quantity * unitPrice, 2, MidpointRounding.AwayFromZero);
}
