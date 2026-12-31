using System.Globalization;
using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Domain.Tests.Entities;

public sealed class DevolutionItemTests
{
    // Valores decimais vão como texto: a conversão de double para decimal no InlineData perde precisão.
    private static decimal Decimal(string valor) => decimal.Parse(valor, CultureInfo.InvariantCulture);

    [Fact]
    public void Create_DevolutionItemComDadosValidos_DeveCriarDevolutionItemPendente()
    {
        var start = DateTime.UtcNow;
        var result = DevolutionItem.Create(1, 2, 0.350m);
        var finish = DateTime.UtcNow;

        Assert.True(result.IsSuccess);

        var item = result.Value!;
        Assert.Equal(1, item.DevolutionId);
        Assert.Equal(2, item.OrderItemId);
        Assert.Equal(0.350m, item.Quantity);
        Assert.Equal(DevolutionItemStatus.Pending, item.Status);
        Assert.InRange(item.CreatedAt, start, finish);
    }

    [Theory]
    [InlineData("0.001")]
    [InlineData("0.350")]
    [InlineData("3")]
    public void Create_DevolutionItemComQuantityValida_DeveCriarDevolutionItem(string quantidade)
    {
        var result = DevolutionItem.Create(1, 2, Decimal(quantidade));

        Assert.True(result.IsSuccess);
        Assert.Equal(Decimal(quantidade), result.Value!.Quantity);
    }

    [Theory]
    [InlineData("0", "A quantidade não pode ser menor ou igual a 0.")]
    [InlineData("-0.001", "A quantidade não pode ser menor ou igual a 0.")]
    [InlineData("0.0001", "A quantidade deve ter no máximo 3 casas decimais.")]
    [InlineData("1.2345", "A quantidade deve ter no máximo 3 casas decimais.")]
    public void Create_DevolutionItemComQuantityInvalida_DeveRetornarError(string quantidade, string erro)
    {
        var result = DevolutionItem.Create(1, 2, Decimal(quantidade));

        Assert.True(result.IsFailure);
        Assert.Equal(erro, result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_DevolutionItemComDevolutionIdInvalido_DeveRetornarError(int devolutionId)
    {
        var result = DevolutionItem.Create(devolutionId, 2, 1m);

        Assert.True(result.IsFailure);
        Assert.Equal("O Id da devolução é obrigatório e não pode ser negativo.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_DevolutionItemComOrderItemIdInvalido_DeveRetornarError(int orderItemId)
    {
        var result = DevolutionItem.Create(1, orderItemId, 1m);

        Assert.True(result.IsFailure);
        Assert.Equal("O Id do item do pedido é obrigatório e não pode ser negativo.", result.Error);
    }
}
