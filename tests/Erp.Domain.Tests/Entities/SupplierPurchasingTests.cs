using System.Globalization;
using Erp.Domain.Entities;

namespace Erp.Domain.Tests.Entities;

public sealed class SupplierPurchasingTests
{
    [Fact]
    public void Create_SupplierPurchasingComDadosValidos_DeveCriarSupplierPurchasingERetornar()
    {
        var start = DateTime.UtcNow;
        var result = SupplierPurchasing.Create(1, 2, 3, 4, 2.5m, 15.75m);
        var finish = DateTime.UtcNow;

        Assert.True(result.IsSuccess);

        var purchasing = result.Value!;
        Assert.Equal(1, purchasing.CompanyId);
        Assert.Equal(2, purchasing.SupplierId);
        Assert.Equal(3, purchasing.ProductId);
        Assert.Equal(4, purchasing.UserId);
        Assert.Equal(2.5m, purchasing.Quantity);
        Assert.Equal(15.75m, purchasing.UnitPrice);
        Assert.Equal(39.38m, purchasing.Total);
        Assert.InRange(purchasing.CreatedAt, start, finish);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_SupplierPurchasingComCompanyIdInvalido_DeveRetornarError(int companyId)
    {
        var result = SupplierPurchasing.Create(companyId, 2, 3, 4, 1m, 10m);

        Assert.True(result.IsFailure);
        Assert.Equal("O Id da empresa não pode ser zerado ou negativo.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_SupplierPurchasingComSupplierIdInvalido_DeveRetornarError(int supplierId)
    {
        var result = SupplierPurchasing.Create(1, supplierId, 3, 4, 1m, 10m);

        Assert.True(result.IsFailure);
        Assert.Equal("O Id do fornecedor é obrigatório e não pode ser negativo.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_SupplierPurchasingComProductIdInvalido_DeveRetornarError(int productId)
    {
        var result = SupplierPurchasing.Create(1, 2, productId, 4, 1m, 10m);

        Assert.True(result.IsFailure);
        Assert.Equal("O Id do produto é obrigatório e não pode ser negativo.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-15.5)]
    public void Create_SupplierPurchasingComUnitPriceZeradoOuNegativo_DeveRetornarError(decimal unitPrice)
    {
        var result = SupplierPurchasing.Create(1, 2, 3, 4, 1m, unitPrice);

        Assert.True(result.IsFailure);
        Assert.Equal("O preço não pode ser menor ou igual a 0.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_SupplierPurchasingComUserIdInvalido_DeveRetornarError(int userId)
    {
        var result = SupplierPurchasing.Create(1, 2, 3, userId, 1m, 10m);

        Assert.True(result.IsFailure);
        Assert.Equal("O Id do usuário é obrigatório e não pode ser negativo.", result.Error);
    }

    [Theory]
    [InlineData("0", "A quantidade não pode ser menor ou igual a 0.")]
    [InlineData("-1", "A quantidade não pode ser menor ou igual a 0.")]
    [InlineData("1.0001", "A quantidade deve ter no máximo 3 casas decimais.")]
    public void Create_SupplierPurchasingComQuantidadeInvalida_DeveRetornarError(string quantity, string erro)
    {
        var result = SupplierPurchasing.Create(1, 2, 3, 4, decimal.Parse(quantity, CultureInfo.InvariantCulture), 10m);

        Assert.True(result.IsFailure);
        Assert.Equal(erro, result.Error);
    }

    [Fact]
    public void Create_SupplierPurchasingComPrecoComTresCasas_DeveRetornarError()
    {
        var result = SupplierPurchasing.Create(1, 2, 3, 4, 1m, 10.001m);

        Assert.True(result.IsFailure);
        Assert.Equal("O preço deve ter no máximo 2 casas decimais.", result.Error);
    }

    [Fact]
    public void Total_MeioCentavo_DeveArredondarParaLongeDoZero()
    {
        var purchasing = SupplierPurchasing.Create(1, 2, 3, 4, 0.5m, 0.25m).Value!;

        Assert.Equal(0.13m, purchasing.Total);
    }
}
