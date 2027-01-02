using System.Globalization;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Rules;
using Erp.Domain.ValueObjects;

namespace Erp.Domain.Tests.Entities;

public sealed class CostTests
{
    private static decimal D(string valor) => decimal.Parse(valor, CultureInfo.InvariantCulture);

    private static Stock Saldo() => Stock.Create(1, 2, 0).Value!;

    [Fact]
    public void Estoque_Entradas_DevemFormarMediaPonderada()
    {
        var stock = Saldo();
        stock.ApplyMovement(10, new StockCost(10, 8));
        stock.ApplyMovement(30, new StockCost(14, 12));

        Assert.Equal(new StockCost(13, 11), stock.Cost);
    }

    [Fact]
    public void Estoque_SaidaEEntradaSemCusto_DevemManterAMedia()
    {
        var stock = Saldo();
        stock.ApplyMovement(10, new StockCost(10, 8));
        stock.ApplyMovement(-10);
        stock.ApplyMovement(3);

        Assert.Equal(new StockCost(10, 8), stock.Cost);
    }

    [Fact]
    public void Estoque_ZeradoComNovaCompra_DeveUsarSoOCustoNovo()
    {
        var stock = Saldo();
        stock.ApplyMovement(10, new StockCost(10, 8));
        stock.ApplyMovement(-10);
        stock.ApplyMovement(1, new StockCost(20, 20));

        Assert.Equal(new StockCost(20, 20), stock.Cost);
    }

    [Fact]
    public void Estoque_SaldoAntigoSemCusto_DeveAssumirOCustoDaEntrada()
    {
        var stock = Saldo();
        stock.ApplyMovement(5);
        Assert.Null(stock.Cost);

        stock.ApplyMovement(5, new StockCost(7, 6));

        Assert.Equal(new StockCost(7, 6), stock.Cost);
    }

    [Fact]
    public void Estoque_DataMedia_DeveSerPonderadaENaoMudarNaSaida()
    {
        var inicio = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var stock = Saldo();
        stock.ApplyMovement(10, new StockCost(1, 1), inicio);
        stock.ApplyMovement(30, new StockCost(1, 1), inicio.AddDays(40));
        stock.ApplyMovement(-20);

        Assert.Equal(inicio.AddDays(30), stock.AverageEntryAt);
    }

    [Fact]
    public void Estoque_CustoZerado_DeveFalharSemAlterar()
    {
        var stock = Saldo();

        Assert.True(stock.ApplyMovement(1, new StockCost(0, 0)).IsFailure);
        Assert.Equal(0, stock.Quantity);
    }

    [Fact]
    public void Compra_DeveCalcularCustoRealELiquido()
    {
        // 10 x 10,00 - 5 + 15 + 10 = 120 real; menos 18 de crédito = 102 líquido.
        var compra = SupplierPurchasing.Create(1, 1, 1, 1, 10, 10, 5, 15, 10, 18).Value!;

        Assert.Equal(120, compra.RealTotal);
        Assert.Equal(102, compra.NetTotal);
        Assert.Equal(new StockCost(12, D("10.2")), compra.UnitCost);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(10, 0)]
    [InlineData(0, 10)]
    public void Compra_ValoresInvalidosOuCustoZerado_DeveFalhar(int desconto, int recuperavel)
        => Assert.True(SupplierPurchasing.Create(1, 1, 1, 1, 1, 10, desconto, 0, 0, recuperavel).IsFailure);

    [Fact]
    public void Pedido_RegisterCosts_DeveCongelarOCustoEIgnorarOutraLoja()
    {
        var order = Order.Create(1, 1).Value!;
        order.AddItem(2, 1, 20, 0);
        var stock = Saldo();
        stock.ApplyMovement(10, new StockCost(10, 8));
        var outra = Stock.Create(9, 2, 0).Value!;
        outra.ApplyMovement(1, new StockCost(99, 99));

        order.RegisterCosts([stock, outra]);
        stock.ApplyMovement(10, new StockCost(50, 50));

        var item = Assert.Single(order.OrderItems);
        Assert.Equal(10, item.UnitRealCost);
        Assert.Equal(8, item.UnitNetCost);
    }

    [Fact]
    public void Transferencia_RegisterCosts_DeveLevarCustoEDataDaOrigem()
    {
        var transfer = StockTransfer.Create(1, 3, 1).Value!;
        transfer.AddItem(2, 1);
        var stock = Saldo();
        stock.ApplyMovement(10, new StockCost(10, 8), new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        transfer.RegisterCosts([stock]);

        var item = Assert.Single(transfer.Items);
        Assert.Equal(new StockCost(10, 8), item.Cost);
        Assert.Equal(stock.AverageEntryAt, item.AcquiredAt);
    }

    [Fact]
    public void Preco_MarkupEMargem_DevemUsarBasesDiferentes()
    {
        Assert.Equal(50, PriceMath.Markup(15, 10));
        Assert.Equal(D("33.33"), PriceMath.Margin(15, 10));
        Assert.Null(PriceMath.Markup(15, 0));
        Assert.Null(PriceMath.Margin(0, 10));
    }

    [Theory]
    [InlineData("10", "50", "15")]
    [InlineData("10.2", "35.5", "13.82")]
    [InlineData("0.001", "0", "0.01")]
    public void Preco_Recomendado_DeveArredondarEmCentavos(string custo, string markup, string esperado)
        => Assert.Equal(D(esperado), PriceMath.RecommendedPrice(D(custo), D(markup)));

    [Theory]
    [InlineData("-1")]
    [InlineData("10000")]
    [InlineData("1.234")]
    public void Markup_Invalido_DeveFalhar(string markup)
    {
        Assert.True(Product.Create("X", ProductType.Unit).Value!.SetMarkup(D(markup)).IsFailure);
        Assert.True(Category.Create("X", null, D(markup)).IsFailure);
    }
}
