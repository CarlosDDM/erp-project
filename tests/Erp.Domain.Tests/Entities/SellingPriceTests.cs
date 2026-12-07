using Erp.Domain.Entities;

namespace Erp.Domain.Tests.Entities;

public sealed class SellingPriceTests
{
    private static readonly int ProductId = 1;

    [Fact]
    public void Create_SellingPriceComDadosValidos_DeveCriarSellingPriceERetornar() 
    {
        var start = DateTime.UtcNow;
        var result = SellingPrice.Create(ProductId, 20.5m);
        var finish = DateTime.UtcNow;

        Assert.True(result.IsSuccess);

        var sellingPrice = result.Value!;

        Assert.Equal(ProductId, sellingPrice.ProductId);
        Assert.Equal(20.5m, sellingPrice.Price);
        Assert.Null(sellingPrice.CompanyId);
        Assert.InRange(sellingPrice.CreatedAt, start, finish);
    }

    [Fact]
    public void Create_SellingPriceComCompanyIdValido_DeveCriarSellingPriceComCompanyId()
    {
        var result = SellingPrice.Create(ProductId, 19.9m, companyId: 2);

        Assert.True(result.IsSuccess);

        var sellingPrice = result.Value!;
        Assert.Equal(ProductId, sellingPrice.ProductId);
        Assert.Equal(19.9m, sellingPrice.Price);
        Assert.Equal(2, sellingPrice.CompanyId);
    }

    [Fact]
    public void Create_SellingPriceProductIdInvalido_DeveRetornarError()
    {
        var result = SellingPrice.Create(0, 20.5m);

        Assert.True(result.IsFailure);

        Assert.Equal("O Id do produto é obrigatório e não pode ser negativo.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-15.5)]
    public void Create_SellingPriceComPriceZeradoOuNegativo_DeveRetornarError(decimal price)
    {
        var result = SellingPrice.Create(ProductId, price);

        Assert.True(result.IsFailure);

        Assert.Equal("O preço não pode ser menor ou igual a 0.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Create_SellingPriceComCompanyIdZeradoOuNegativo_DeveRetornarError(int companyId)
    {
        var result = SellingPrice.Create(ProductId, 20.5m, companyId: companyId);

        Assert.True(result.IsFailure);
        Assert.Equal("O Id da empresa não pode ser zerado ou negativo.", result.Error);
    }
}
