using System.Globalization;
using Erp.Domain.Entities;

namespace Erp.Domain.Tests.Entities;

public sealed class StockTests
{
    // Valores com 3 casas vão como texto: a conversão de double para decimal no InlineData perde precisão.
    private static decimal Decimal(string valor) => decimal.Parse(valor, CultureInfo.InvariantCulture);

    private static Stock CriarStock(decimal quantity = 10m) => Stock.Create(1, 2, quantity).Value!;

    [Fact]
    public void Create_StockComDadosValidos_DeveCriarStockERetornar()
    {
        var start = DateTime.UtcNow;
        var result = Stock.Create(1, 2, 10.125m);
        var finish = DateTime.UtcNow;

        Assert.True(result.IsSuccess);

        var stock = result.Value!;
        Assert.Equal(1, stock.CompanyId);
        Assert.Equal(2, stock.ProductId);
        Assert.Equal(10.125m, stock.Quantity);
        Assert.InRange(stock.CreatedAt, start, finish);
        Assert.Null(stock.UpdatedAt);
    }

    [Fact]
    public void Create_StockComQuantityZero_DeveCriarStock()
    {
        var result = Stock.Create(1, 2, 0m);

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_StockComCompanyIdInvalido_DeveRetornarError(int companyId)
    {
        var result = Stock.Create(companyId, 2, 10m);

        Assert.True(result.IsFailure);
        Assert.Equal("O Id da company é obrigatório e não pode ser negativo.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_StockComProductIdInvalido_DeveRetornarError(int productId)
    {
        var result = Stock.Create(1, productId, 10m);

        Assert.True(result.IsFailure);
        Assert.Equal("O id do product é obrigatório e não pode ser negativo.", result.Error);
    }

    [Fact]
    public void Create_StockComQuantityNegativa_DeveRetornarError()
    {
        var result = Stock.Create(1, 2, -0.001m);

        Assert.True(result.IsFailure);
        Assert.Equal("Quantity não pode ser negativa.", result.Error);
    }

    [Fact]
    public void Create_StockComMaisDeTresCasasDecimais_DeveRetornarError()
    {
        var result = Stock.Create(1, 2, 1.0001m);

        Assert.True(result.IsFailure);
        Assert.Equal("Quantity deve ter no máximo 3 casas decimais.", result.Error);
    }

    [Theory]
    [InlineData("5.5", "15.5")]
    [InlineData("-4.001", "5.999")]
    [InlineData("-10", "0")]
    public void ApplyMovement_QuantidadeValida_DeveAtualizarSaldo(string quantidade, string saldoEsperado)
    {
        var movimento = Decimal(quantidade);
        var esperado = Decimal(saldoEsperado);
        var stock = CriarStock();
        var start = DateTime.UtcNow;

        var result = stock.ApplyMovement(movimento);

        Assert.True(result.IsSuccess);
        Assert.Equal(esperado, stock.Quantity);
        Assert.NotNull(stock.UpdatedAt);
        Assert.InRange(stock.UpdatedAt.Value, start, DateTime.UtcNow);
    }

    [Theory]
    [InlineData("0", "A quantidade da movimentação não pode ser zero.")]
    [InlineData("1.0001", "Quantity deve ter no máximo 3 casas decimais.")]
    [InlineData("-10.001", "Estoque insuficiente para a movimentação.")]
    public void ApplyMovement_QuantidadeInvalida_DeveRetornarErrorSemAlterarEstado(string quantidade, string erro)
    {
        var movimento = Decimal(quantidade);
        var stock = CriarStock();

        var result = stock.ApplyMovement(movimento);

        Assert.True(result.IsFailure);
        Assert.Equal(erro, result.Error);
        Assert.Equal(10m, stock.Quantity);
        Assert.Null(stock.UpdatedAt);
    }
}
