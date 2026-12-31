using Erp.Domain.Entities;

namespace Erp.Domain.Tests.Entities;

public sealed class SupplierPurchasingTests
{
    [Fact]
    public void Create_SupplierPurchasingComDadosValidos_DeveCriarSupplierPurchasingERetornar()
    {
        var start = DateTime.UtcNow;
        var result = SupplierPurchasing.Create(1, 2, 3, 15.75m);
        var finish = DateTime.UtcNow;

        Assert.True(result.IsSuccess);

        var purchasing = result.Value!;
        Assert.Equal(1, purchasing.CompanyId);
        Assert.Equal(2, purchasing.SupplierId);
        Assert.Equal(3, purchasing.ProductId);
        Assert.Equal(15.75m, purchasing.UnitPrice);
        Assert.InRange(purchasing.CreatedAt, start, finish);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_SupplierPurchasingComCompanyIdInvalido_DeveRetornarError(int companyId)
    {
        var result = SupplierPurchasing.Create(companyId, 2, 3, 10m);

        Assert.True(result.IsFailure);
        Assert.Equal("O Id da empresa não pode ser zerado ou negativo.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_SupplierPurchasingComSupplierIdInvalido_DeveRetornarError(int supplierId)
    {
        var result = SupplierPurchasing.Create(1, supplierId, 3, 10m);

        Assert.True(result.IsFailure);
        Assert.Equal("O Id do fornecedor é obrigatório e não pode ser negativo.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_SupplierPurchasingComProductIdInvalido_DeveRetornarError(int productId)
    {
        var result = SupplierPurchasing.Create(1, 2, productId, 10m);

        Assert.True(result.IsFailure);
        Assert.Equal("O Id do produto é obrigatório e não pode ser negativo.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-15.5)]
    public void Create_SupplierPurchasingComUnitPriceZeradoOuNegativo_DeveRetornarError(decimal unitPrice)
    {
        var result = SupplierPurchasing.Create(1, 2, 3, unitPrice);

        Assert.True(result.IsFailure);
        Assert.Equal("O preço não pode ser menor ou igual a 0.", result.Error);
    }
}
