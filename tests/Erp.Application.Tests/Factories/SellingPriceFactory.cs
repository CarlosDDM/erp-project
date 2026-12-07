using Erp.Domain.Entities;

namespace Erp.Application.Tests.Factories;

public static class SellingPriceFactory
{
    public static readonly int DefaultProductId = 1;
    public const decimal DefaultPrice = 25.50m;

    public static SellingPrice Criar()
        => SellingPrice.Create(DefaultProductId, DefaultPrice).Value!;

    public static SellingPrice Criar(int productId, decimal price, int? companyId = null)
        => SellingPrice.Create(productId, price, companyId).Value!;
}
