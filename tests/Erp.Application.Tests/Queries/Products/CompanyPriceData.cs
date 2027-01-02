using Erp.Application.Tests.Factories;
using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Application.Tests.Queries.Products;

internal static class CompanyPriceData
{
    public const int MatrizId = 2;
    public const int FilialId = 5;

    private static readonly DateTime BaseTime = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    public static Company CriarFilial()
    {
        var company = Company.Create("Filial Centro", CompanyType.Filial, parentCompanyId: MatrizId).Value!;
        typeof(Company).GetProperty(nameof(Company.Id))!.SetValue(company, FilialId);
        return company;
    }

    public static Company CriarFilialDesabilitada()
    {
        var company = CriarFilial();
        company.DisableCompany();
        return company;
    }

    public static Product CriarProductComPrecoDaFilialMaisRecente()
        => CriarProduct((10.00m, null), (11.00m, MatrizId), (9.00m, FilialId));

    public static Product CriarProductComPrecoDaMatriz()
        => CriarProduct((10.00m, null), (11.00m, MatrizId));

    // Cada preço é uma hora mais recente que o anterior.
    private static Product CriarProduct(params (decimal Price, int? CompanyId)[] prices)
    {
        var product = ProductFactory.CriarProductValido();

        for (var i = 0; i < prices.Length; i++)
        {
            var sellingPrice = SellingPriceFactory.Criar(1, prices[i].Price, prices[i].CompanyId);
            typeof(SellingPrice).GetProperty(nameof(SellingPrice.CreatedAt))!.SetValue(sellingPrice, BaseTime.AddHours(i));
            product.AddSellingPrice(sellingPrice);
        }

        return product;
    }
}
