using Erp.Domain.Common;

namespace Erp.Domain.Entities;

public sealed class SellingPrice
{
    public int Id { get; private set; }
    public int ProductId { get; private set; }
    public int? CompanyId { get; private set; }
    public decimal Price { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private SellingPrice() { }

    private SellingPrice(int productId, decimal price, int? companyId = null) 
    {
        this.ProductId = productId;
        this.Price = price;
        this.CompanyId = companyId;
        this.CreatedAt = DateTime.UtcNow;
    }

    public static Result<SellingPrice> Create(int productId, decimal price, int? companyId = null)
    {
        if (productId <= 0)
            return Result<SellingPrice>.Fail("O Id do produto é obrigatório e não pode ser negativo.");

        if (price <= 0)
            return Result<SellingPrice>.Fail("O preço não pode ser menor ou igual a 0.");

        if (companyId is not null && companyId <= 0)
            return Result<SellingPrice>.Fail("O Id da empresa não pode ser zerado ou negativo.");

        return Result<SellingPrice>.Ok(new SellingPrice(productId, price, companyId));
    }
}
