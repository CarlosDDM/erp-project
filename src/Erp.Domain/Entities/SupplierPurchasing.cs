using Erp.Domain.Common;

namespace Erp.Domain.Entities;

public sealed class SupplierPurchasing
{
    public int Id { get; private set; }
    public int CompanyId { get; private set; }
    public int SupplierId { get; private set; }
    public int ProductId { get; private set; }
    public decimal UnitPrice { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private SupplierPurchasing() { }

    private SupplierPurchasing(int companyId, int supplierId, int productId, decimal unitPrice)
    {
        this.CompanyId = companyId;
        this.SupplierId = supplierId;
        this.ProductId = productId;
        this.UnitPrice = unitPrice;
        this.CreatedAt = DateTime.UtcNow;
    }

    public static Result<SupplierPurchasing> Create(int companyId, int supplierId, int productId, decimal unitPrice)
    {
        if (companyId <= 0)
            return Result<SupplierPurchasing>.Fail("O Id da empresa não pode ser zerado ou negativo.");

        if (supplierId <= 0)
            return Result<SupplierPurchasing>.Fail("O Id do fornecedor é obrigatório e não pode ser negativo.");

        if (productId <= 0)
            return Result<SupplierPurchasing>.Fail("O Id do produto é obrigatório e não pode ser negativo.");

        if (unitPrice <= 0)
            return Result<SupplierPurchasing>.Fail("O preço não pode ser menor ou igual a 0.");

        return Result<SupplierPurchasing>.Ok(new SupplierPurchasing(companyId, supplierId, productId, unitPrice));
    }
}
