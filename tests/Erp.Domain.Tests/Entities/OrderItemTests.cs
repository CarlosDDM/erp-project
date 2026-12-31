using System.Globalization;
using Erp.Domain.Entities;

namespace Erp.Domain.Tests.Entities;

public sealed class OrderItemTests
{
    // Valores decimais vão como texto: a conversão de double para decimal no InlineData perde precisão.
    private static decimal Decimal(string valor) => decimal.Parse(valor, CultureInfo.InvariantCulture);

    [Fact]
    public void Create_OrderItemComDadosValidos_DeveCriarOrderItemERetornar()
    {
        var start = DateTime.UtcNow;
        var result = OrderItem.Create(1, 2, 0.350m, 20.5m, 1.5m);
        var finish = DateTime.UtcNow;

        Assert.True(result.IsSuccess);

        var item = result.Value!;
        Assert.Equal(1, item.OrderId);
        Assert.Equal(2, item.ProductId);
        Assert.Equal(0.350m, item.Quantity);
        Assert.Equal(20.5m, item.UnitPrice);
        Assert.Equal(1.5m, item.Discount);
        Assert.InRange(item.CreatedAt, start, finish);
    }

    [Theory]
    [InlineData("0.001")]
    [InlineData("0.350")]
    [InlineData("3")]
    [InlineData("1.50000")]
    public void Create_OrderItemComQuantityValida_DeveCriarOrderItem(string quantidade)
    {
        var result = OrderItem.Create(1, 2, Decimal(quantidade), 10m, 0m);

        Assert.True(result.IsSuccess);
        Assert.Equal(Decimal(quantidade), result.Value!.Quantity);
    }

    [Theory]
    [InlineData("0", "Quantity precisa ser um valor positivo.")]
    [InlineData("-0.001", "Quantity precisa ser um valor positivo.")]
    [InlineData("0.0001", "Quantity deve ter no máximo 3 casas decimais.")]
    [InlineData("1.2345", "Quantity deve ter no máximo 3 casas decimais.")]
    public void Create_OrderItemComQuantityInvalida_DeveRetornarError(string quantidade, string erro)
    {
        var result = OrderItem.Create(1, 2, Decimal(quantidade), 10m, 0m);

        Assert.True(result.IsFailure);
        Assert.Equal(erro, result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_OrderItemComOrderIdInvalido_DeveRetornarError(int orderId)
    {
        var result = OrderItem.Create(orderId, 2, 1m, 10m, 0m);

        Assert.True(result.IsFailure);
        Assert.Equal("OrderId não pode ser negativo ou menor que zero", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_OrderItemComProductIdInvalido_DeveRetornarError(int productId)
    {
        var result = OrderItem.Create(1, productId, 1m, 10m, 0m);

        Assert.True(result.IsFailure);
        Assert.Equal("ProductId não pode ser negativo ou menor que zero", result.Error);
    }

    [Fact]
    public void Create_OrderItemComUnitPriceNegativo_DeveRetornarError()
    {
        var result = OrderItem.Create(1, 2, 1m, -0.01m, 0m);

        Assert.True(result.IsFailure);
        Assert.Equal("UnitPrice precisa ser um valor positivo.", result.Error);
    }

    [Fact]
    public void Create_OrderItemComDiscountNegativo_DeveRetornarError()
    {
        var result = OrderItem.Create(1, 2, 1m, 10m, -0.01m);

        Assert.True(result.IsFailure);
        Assert.Equal("Discount precisa ser um valor positivo.", result.Error);
    }

    [Theory]
    [InlineData("1", "10", "0", "10.00")]
    [InlineData("0.350", "20.50", "1.50", "5.68")]
    [InlineData("0.125", "0.20", "0", "0.03")]
    [InlineData("2", "5", "10", "0")]
    public void Total_DeveArredondarOValorBrutoEDescontar(string quantidade, string preco, string desconto, string total)
    {
        var item = OrderItem.Create(1, 2, Decimal(quantidade), Decimal(preco), Decimal(desconto)).Value!;

        Assert.Equal(Decimal(total), item.Total);
    }

    [Theory]
    [InlineData("10.01", "O desconto não pode ser maior que o valor do item.")]
    [InlineData("0.001", "Discount deve ter no máximo 2 casas decimais.")]
    public void Create_OrderItemComDiscountInvalido_DeveRetornarError(string desconto, string erro)
    {
        var result = OrderItem.Create(1, 2, 1m, 10m, Decimal(desconto));

        Assert.True(result.IsFailure);
        Assert.Equal(erro, result.Error);
    }
}
