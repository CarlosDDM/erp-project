using Erp.Domain.Common;

namespace Erp.Domain.Entities;

public sealed class Stock
{
    public int Id { get; private set; }
    public int CompanyId { get; private set; }
    public int ProductId { get; private set; }
    public decimal Quantity { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private Stock() { }

    private Stock(int companyId, int productId, decimal quantity)
    {
        this.CompanyId = companyId;
        this.ProductId = productId;
        this.Quantity = quantity;
        this.CreatedAt = DateTime.UtcNow;
    }

    public static Result<Stock> Create(int companyId, int productId, decimal quantity)
    {
        if (companyId <= 0)
            return Result<Stock>.Fail("O Id da company é obrigatório e não pode ser negativo.");

        if (productId <= 0)
            return Result<Stock>.Fail("O id do product é obrigatório e não pode ser negativo.");

        if (quantity < 0)
            return Result<Stock>.Fail("Quantity não pode ser negativa.");

        if (decimal.Round(quantity, 3) != quantity)
            return Result<Stock>.Fail("Quantity deve ter no máximo 3 casas decimais.");

        return Result<Stock>.Ok(new Stock(companyId, productId, quantity));
    }

    public Result ApplyMovement(decimal quantity)
    {
        if (quantity == 0)
            return Result.Fail("A quantidade da movimentação não pode ser zero.");

        if (decimal.Round(quantity, 3) != quantity)
            return Result.Fail("Quantity deve ter no máximo 3 casas decimais.");

        if (this.Quantity + quantity < 0)
            return Result.Fail("Estoque insuficiente para a movimentação.");

        this.Quantity += quantity;
        this.UpdatedAt = DateTime.UtcNow;
        return Result.Ok();
    }
}
