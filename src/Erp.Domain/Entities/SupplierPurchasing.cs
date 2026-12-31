using Erp.Domain.Common;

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
    public DateTime CreatedAt { get; private set; }

    /// <summary>Total da linha; calculado, não é gravado.</summary>
    public decimal Total => decimal.Round(this.Quantity * this.UnitPrice, 2, MidpointRounding.AwayFromZero);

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
        decimal quantity, decimal unitPrice)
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

        return Result<SupplierPurchasing>.Ok(
            new SupplierPurchasing(companyId, supplierId, productId, userId, quantity, unitPrice));
    }
}
