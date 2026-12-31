using Erp.Domain.Entities;

namespace Erp.Domain.Tests.Entities;

public sealed class StockTransferItemTests
{
    [Fact]
    public void Create_ItemComDadosValidos_DeveCriarSemTransferId()
    {
        var result = StockTransferItem.Create(1, 0.001m);

        Assert.True(result.IsSuccess);

        var item = result.Value!;
        Assert.Equal(1, item.ProductId);
        Assert.Equal(0.001m, item.Quantity);
        Assert.Equal(0, item.TransferId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_ItemComProductIdInvalido_DeveRetornarError(int productId)
    {
        var result = StockTransferItem.Create(productId, 1m);

        Assert.True(result.IsFailure);
        Assert.Equal("O Id do produto é obrigatório e não pode ser negativo.", result.Error);
    }

    [Theory]
    [InlineData(0, "A quantidade não pode ser menor ou igual a 0.")]
    [InlineData(-1, "A quantidade não pode ser menor ou igual a 0.")]
    [InlineData(1.0001, "A quantidade deve ter no máximo 3 casas decimais.")]
    public void Create_ItemComQuantidadeInvalida_DeveRetornarError(decimal quantity, string erro)
    {
        var result = StockTransferItem.Create(1, quantity);

        Assert.True(result.IsFailure);
        Assert.Equal(erro, result.Error);
    }
}
