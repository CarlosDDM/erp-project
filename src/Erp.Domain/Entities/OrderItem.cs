using Erp.Domain.Common;
using Erp.Domain.ValueObjects;

namespace Erp.Domain.Entities;

public sealed class OrderItem
{
    public const decimal MaxQuantity = 999_999_999m;

    public int Id { get; private set; }
    public int OrderId { get; private set; }
    public int ProductId { get; private set; }
    /// <summary>Sempre em unidades do produto, também quando a linha é de embalagem.</summary>
    public decimal Quantity { get; private set; }

    /// <summary>
    /// Preço de cada item vendido: da unidade ou, numa linha de embalagem, da embalagem inteira. O total sai dele,
    /// e nunca de um preço por unidade arredondado: 12 unidades por R$ 100,00 somam R$ 100,00.
    /// </summary>
    public decimal UnitPrice { get; private set; }
    public decimal Discount { get; private set; }

    /// <summary>Custos médios no momento da venda; nulos se o produto não tinha custo.</summary>
    public decimal? UnitRealCost { get; private set; }
    public decimal? UnitNetCost { get; private set; }

    public DateTime CreatedAt { get; private set; }

    /// <summary>Nulo é venda avulsa.</summary>
    public int? PackagingId { get; private set; }

    /// <summary>Nome e unidades de quando foi vendida: mudar a embalagem não reescreve o histórico.</summary>
    public string? PackagingName { get; private set; }
    public int PackageUnits { get; private set; } = 1;

    /// <summary>Quantas embalagens (ou unidades, na venda avulsa).</summary>
    public decimal Packages => this.Quantity / this.PackageUnits;

    /// <summary>Calculado; não é gravado.</summary>
    public decimal Total => CalculateTotal(this.Packages, this.UnitPrice, this.Discount);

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
            return Result<OrderItem>.Fail("Informe uma venda válida.");

        return CreateLine(orderId, productId, quantity, unitPrice, discount);
    }

    /// <summary>Usado pelo pedido, que pode ainda não ter Id (o EF preenche a chave ao gravar).</summary>
    internal static Result<OrderItem> CreateLine(int orderId, int productId, decimal quantity, decimal unitPrice, decimal discount,
        SalePackage? package = null)
    {
        if (productId <= 0)
            return Result<OrderItem>.Fail("Informe um produto válido.");

        var line = ValidateLine(quantity, unitPrice, discount);

        if (line.IsFailure)
            return Result<OrderItem>.Fail(line.Error, line.ErrorType);

        var item = new OrderItem(orderId, productId, quantity * (package?.Units ?? 1), unitPrice, discount)
        {
            PackagingId = package?.Id,
            PackagingName = package?.Name,
            PackageUnits = package?.Units ?? 1
        };

        return Result<OrderItem>.Ok(item);
    }

    internal void RegisterCost(StockCost? cost)
    {
        this.UnitRealCost = cost?.Real;
        this.UnitNetCost = cost?.Net;
    }

    /// <summary>A quantidade vem em embalagens (ou unidades, na venda avulsa).</summary>
    internal void Change(decimal packages, decimal discount)
    {
        this.Quantity = packages * this.PackageUnits;
        this.Discount = discount;
    }

    public static decimal CalculateTotal(decimal quantity, decimal unitPrice, decimal discount)
        => Gross(quantity, unitPrice) - discount;

    public static Result ValidateValues(decimal quantity, decimal discount)
    {
        if (quantity <= 0)
            return Result.Fail("A quantidade deve ser maior que zero.");

        if (quantity > MaxQuantity)
            return Result.Fail("A quantidade está fora do limite permitido.");

        if (decimal.Round(quantity, 3) != quantity)
            return Result.Fail("A quantidade deve ter no máximo 3 casas decimais.");

        if (discount < 0)
            return Result.Fail("O desconto não pode ser negativo.");

        if (decimal.Round(discount, 2) != discount)
            return Result.Fail("O desconto deve ter no máximo 2 casas decimais.");

        return Result.Ok();
    }

    internal static Result ValidateLine(decimal quantity, decimal unitPrice, decimal discount)
    {
        var values = ValidateValues(quantity, discount);

        if (values.IsFailure)
            return values;

        if (unitPrice < 0)
            return Result.Fail("O preço unitário deve ser maior que zero.");

        if (unitPrice > Order.MaxAmount || quantity * unitPrice > Order.MaxAmount)
            return Result.Fail("O valor do item está fora do limite permitido.");

        if (discount > Gross(quantity, unitPrice))
            return Result.Fail("O desconto não pode ser maior que o valor do item.");

        return Result.Ok();
    }

    private static decimal Gross(decimal quantity, decimal unitPrice)
        => decimal.Round(quantity * unitPrice, 2, MidpointRounding.AwayFromZero);
}
