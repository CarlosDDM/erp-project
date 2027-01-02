using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.ValueObjects;

namespace Erp.Domain.Tests.Entities;

public sealed class ProductPackagingTests
{
    private static readonly SalePackage Caixa = new(9, "Caixa com 12", 12);

    private static Order Venda()
    {
        var order = Order.Create(1, 1).Value!;
        typeof(Order).GetProperty(nameof(Order.Id))!.SetValue(order, 5);
        return order;
    }

    private static void DarIds(Order order)
    {
        var id = 1;

        foreach (var item in order.OrderItems)
            typeof(OrderItem).GetProperty(nameof(OrderItem.Id))!.SetValue(item, id++);
    }

    [Theory]
    [InlineData("", 12, null)]
    [InlineData("Caixa", 1, null)]
    [InlineData("Caixa", 100_001, null)]
    [InlineData("Caixa", 12, "123")]
    public void Create_ValoresInvalidos_DeveRecusar(string name, int units, string? barcode)
        => Assert.True(ProductPackaging.Create(1, name, units, barcode).IsFailure);

    [Fact]
    public void Preco_SemProprio_DeveSerUnidadesVezesAUnidade_EComProprio_OProprio()
    {
        var packaging = ProductPackaging.Create(1, "Caixa", 12).Value!;

        Assert.Equal(120m, packaging.PriceFor(10m));
        Assert.Null(packaging.PriceFor(null));

        packaging.AddPrice(PackagingPrice.Create(0, 100m).Value!);
        Assert.Equal(100m, packaging.PriceFor(10m));
        Assert.Equal(100m, packaging.PriceFor(null));

        packaging.AddPrice(PackagingPrice.Create(0, 90m, companyId: 2).Value!);
        Assert.Equal(90m, packaging.PriceFor(10m, companyId: 2));
        Assert.Equal(100m, packaging.PriceFor(10m, companyId: 3));
        Assert.Equal(90m, packaging.PriceFor(10m, companyId: 4, parentCompanyId: 2));
    }

    [Fact]
    public async Task Preco_Nulo_DeveVoltarACalcularPelasUnidades()
    {
        var packaging = ProductPackaging.Create(1, "Caixa", 6).Value!;
        packaging.AddPrice(PackagingPrice.Create(0, 50m).Value!);
        await Task.Delay(5);
        packaging.AddPrice(PackagingPrice.Create(0, null).Value!);

        Assert.Equal(60m, packaging.PriceFor(10m));
        Assert.Null(packaging.CurrentOwnPrice());
    }

    [Fact]
    public void Venda_CaixaEUnidadeDoMesmoProduto_SaoDuasLinhasEmUnidades()
    {
        var order = Venda();

        Assert.True(order.AddItem(1, 1m, 100m, 0m, Caixa).IsSuccess);
        Assert.True(order.AddItem(1, 3m, 10m, 0m).IsSuccess);
        Assert.True(order.AddItem(1, 1m, 999m, 0m, Caixa).IsSuccess);

        Assert.Equal([(24m, 100m, 200m), (3m, 10m, 30m)], order.OrderItems.Select(i => (i.Quantity, i.UnitPrice, i.Total)));
        Assert.Equal(230m, order.Amount);
    }

    [Fact]
    public void Venda_AlterarERetirar_ValemPorEmbalagem()
    {
        var order = Venda();
        order.AddItem(1, 1m, 100m, 0m, Caixa);
        order.AddItem(1, 3m, 10m, 0m);

        Assert.True(order.UpdateItem(1, 2m, 0m, Caixa.Id).IsSuccess);
        Assert.True(order.UpdateItem(1, 1.5m, 0m, Caixa.Id).IsFailure);
        Assert.Equal(230m, order.Amount);

        Assert.True(order.RemoveItem(1, Caixa.Id).IsSuccess);
        Assert.Equal(3m, Assert.Single(order.OrderItems).Quantity);
        Assert.Equal(ErrorType.NotFound, order.RemoveItem(1, Caixa.Id).ErrorType);
    }

    [Fact]
    public void Venda_EmbalagemQueMudouDeTamanho_NaoSomaNaLinhaAntiga()
    {
        var order = Venda();
        order.AddItem(1, 1m, 100m, 0m, Caixa);

        var result = order.AddItem(1, 1m, 100m, 0m, Caixa with { Units = 10 });

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        Assert.Equal(12m, Assert.Single(order.OrderItems).Quantity);
    }

    [Fact]
    public void Devolucao_DeCinqueDepoisSete_DeveSomarExatamenteOPago()
    {
        var order = Venda();
        order.AddItem(1, 1m, 100m, 0m, Caixa);
        order.Checkout([new(OrderPaymentMethod.Pix, 100m)]);
        DarIds(order);

        var first = order.AddDevolution(1, 1, null, [new(1, 5m)]).Value!;
        var second = order.AddDevolution(1, 1, null, [new(1, 7m)]).Value!;

        Assert.Equal(41.67m, first.DevolutionItems.Single().RefundAmount);
        Assert.Equal(58.33m, second.DevolutionItems.Single().RefundAmount);
        Assert.True(order.AddDevolution(1, 1, null, [new(1, 1m)]).IsFailure);
    }

    [Fact]
    public void Custo_DeveValerParaTodasAsLinhasDoProduto()
    {
        var order = Venda();
        order.AddItem(1, 1m, 100m, 0m, Caixa);
        order.AddItem(1, 1m, 10m, 0m);
        var stock = Stock.Create(1, 1, 0).Value!;
        stock.ApplyMovement(50m, new StockCost(4m, 3m));

        order.RegisterCosts([stock]);

        Assert.All(order.OrderItems, i => Assert.Equal((4m, 3m), (i.UnitRealCost, i.UnitNetCost)));
    }

    [Theory]
    [InlineData(6, true)]
    [InlineData(12, true)]
    [InlineData(8, false)]
    public void Multiplo_DeveValerSobreAsUnidades(int units, bool ok)
    {
        var product = Product.Create("Cerveja", ProductType.Unit).Value!;
        product.SetSaleMultiple(6);

        Assert.Equal(ok, product.ValidateSaleMultiple(units).IsSuccess);
    }

    [Fact]
    public void Multiplo_SoProdutoPorUnidade_EUmTiraOMultiplo()
    {
        var kilo = Product.Create("Queijo", ProductType.Kg).Value!;
        Assert.True(kilo.SetSaleMultiple(2).IsFailure);
        Assert.True(kilo.SetSaleMultiple(null).IsSuccess);

        var unit = Product.Create("Cerveja", ProductType.Unit).Value!;
        unit.SetSaleMultiple(6);
        Assert.True(unit.Update("Cerveja", ProductType.Kg).IsFailure);
        unit.SetSaleMultiple(1);
        Assert.Null(unit.SaleMultiple);
        Assert.True(unit.Update("Cerveja", ProductType.Kg).IsSuccess);
    }
}
