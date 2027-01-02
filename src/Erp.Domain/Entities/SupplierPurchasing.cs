using Erp.Domain.Common;
using Erp.Domain.ValueObjects;

namespace Erp.Domain.Entities;

public sealed class SupplierPurchasing
{
    public int Id { get; private set; }
    public int CompanyId { get; private set; }
    public int SupplierId { get; private set; }
    public int ProductId { get; private set; }
    public int UserId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }

    /// <summary>Valores da linha inteira, não por unidade.</summary>
    public decimal Discount { get; private set; }
    public decimal Freight { get; private set; }

    /// <summary>Impostos que aumentam o custo, como IPI e ICMS-ST.</summary>
    public decimal AddedTaxes { get; private set; }

    /// <summary>Impostos que voltam como crédito, como ICMS, PIS e COFINS.</summary>
    public decimal RecoverableTaxes { get; private set; }

    public DateTime CreatedAt { get; private set; }

    /// <summary>Nota que gerou a linha; nulo nas compras anteriores à entrada de mercadoria.</summary>
    public int? ReceiptId { get; private set; }

    /// <summary>Total da linha quando ele vem da nota, para fechar em centavos; nulo nas compras antigas.</summary>
    public decimal? Amount { get; private set; }

    /// <summary>Total da linha.</summary>
    public decimal Total => this.Amount ?? decimal.Round(this.Quantity * this.UnitPrice, 2, MidpointRounding.AwayFromZero);

    public decimal RealTotal => this.Total - this.Discount + this.Freight + this.AddedTaxes;
    public decimal NetTotal => this.RealTotal - this.RecoverableTaxes;

    public StockCost UnitCost => new(PerUnit(this.RealTotal), PerUnit(this.NetTotal));

    private SupplierPurchasing() { }

    private SupplierPurchasing(int companyId, int supplierId, int productId, int userId, decimal quantity, decimal unitPrice)
    {
        this.CompanyId = companyId;
        this.SupplierId = supplierId;
        this.ProductId = productId;
        this.UserId = userId;
        this.Quantity = quantity;
        this.UnitPrice = unitPrice;
        this.CreatedAt = DateTime.UtcNow;
    }

    public static Result<SupplierPurchasing> Create(int companyId, int supplierId, int productId, int userId,
        decimal quantity, decimal unitPrice, decimal discount = 0, decimal freight = 0, decimal addedTaxes = 0,
        decimal recoverableTaxes = 0)
    {
        if (companyId <= 0)
            return Result<SupplierPurchasing>.Fail("O Id da empresa não pode ser zerado ou negativo.");

        if (supplierId <= 0)
            return Result<SupplierPurchasing>.Fail("O Id do fornecedor é obrigatório e não pode ser negativo.");

        if (productId <= 0)
            return Result<SupplierPurchasing>.Fail("O Id do produto é obrigatório e não pode ser negativo.");

        if (userId <= 0)
            return Result<SupplierPurchasing>.Fail("O Id do usuário é obrigatório e não pode ser negativo.");

        if (quantity <= 0)
            return Result<SupplierPurchasing>.Fail("A quantidade não pode ser menor ou igual a 0.");

        if (decimal.Round(quantity, 3) != quantity)
            return Result<SupplierPurchasing>.Fail("A quantidade deve ter no máximo 3 casas decimais.");

        if (unitPrice <= 0)
            return Result<SupplierPurchasing>.Fail("O preço não pode ser menor ou igual a 0.");

        if (decimal.Round(unitPrice, 2) != unitPrice)
            return Result<SupplierPurchasing>.Fail("O preço deve ter no máximo 2 casas decimais.");

        decimal[] extras = [discount, freight, addedTaxes, recoverableTaxes];

        if (extras.Any(v => v < 0))
            return Result<SupplierPurchasing>.Fail("Desconto, frete e impostos não podem ser negativos.");

        if (extras.Any(v => v > Order.MaxAmount))
            return Result<SupplierPurchasing>.Fail("Desconto, frete ou impostos estão fora do limite permitido.");

        if (extras.Any(v => decimal.Round(v, 2) != v))
            return Result<SupplierPurchasing>.Fail("Desconto, frete e impostos devem ter no máximo 2 casas decimais.");

        var purchasing = new SupplierPurchasing(companyId, supplierId, productId, userId, quantity, unitPrice)
        {
            Discount = discount,
            Freight = freight,
            AddedTaxes = addedTaxes,
            RecoverableTaxes = recoverableTaxes
        };

        if (purchasing.UnitCost.Real <= 0 || purchasing.UnitCost.Net <= 0)
            return Result<SupplierPurchasing>.Fail("O custo da linha, depois de desconto e impostos, deve ser maior que zero.");

        return Result<SupplierPurchasing>.Ok(purchasing);
    }

    /// <summary>A parte de uma nota concluída. Os valores já vêm divididos e conferidos.</summary>
    public static SupplierPurchasing ForReceipt(int receiptId, int companyId, int supplierId, int productId, int userId,
        decimal quantity, decimal amount, decimal discount, decimal freight, decimal addedTaxes, decimal recoverableTaxes)
        => new(companyId, supplierId, productId, userId, quantity,
            decimal.Round(amount / quantity, 6, MidpointRounding.AwayFromZero))
        {
            ReceiptId = receiptId,
            Amount = amount,
            Discount = discount,
            Freight = freight,
            AddedTaxes = addedTaxes,
            RecoverableTaxes = recoverableTaxes
        };

    private decimal PerUnit(decimal total)
        => decimal.Round(total / this.Quantity, StockCost.Decimals, MidpointRounding.AwayFromZero);
}
