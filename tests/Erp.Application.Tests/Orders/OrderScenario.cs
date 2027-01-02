using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.DTOs.Responses;
using Erp.Application.Tests.Stocks;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;

namespace Erp.Application.Tests.Orders;

/// <summary>
/// Cenário de venda: produto 1 (unidade, R$ 10,00) e produto 2 (Kg, R$ 20,50) com 10 em estoque na empresa 1.
/// </summary>
internal sealed class OrderScenario
{
    public const string Barcode = "7890000000017";

    public StockScenario Base { get; } = new();
    public IOrderRepository Orders { get; } = Substitute.For<IOrderRepository>();
    public List<Order> Added { get; } = [];
    public List<Product> Catalog { get; } = [];
    public ICashSessionRepository CashSessions { get; } = Substitute.For<ICashSessionRepository>();
    public ISystemOptionsRepository Options { get; } = Substitute.For<ISystemOptionsRepository>();

    /// <summary>Caixas abertos na empresa 1: Id 3 do usuário 1 e Id 4 do usuário 2, com 100,00 de abertura.</summary>
    public CashSession Caixa { get; private set; } = null!;
    public CashSession CaixaDoUsuario2 { get; private set; } = null!;

    /// <summary>Vendas já gravadas nos caixas, por forma de pagamento.</summary>
    public Dictionary<OrderPaymentMethod, decimal> Vendas { get; } = [];

    public OrderScenario()
    {
        Catalog.Add(Produto(1, ProductType.Unit, 10m, Barcode));
        Catalog.Add(Produto(2, ProductType.Kg, 20.50m));
        Base.Stock.Com(1, 1, 10m);
        Base.Stock.Com(1, 2, 10m);

        Base.Products.ListForSaleAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<IReadOnlyCollection<string>>(),
                Arg.Any<Company>(), Arg.Any<CancellationToken>())
            .Returns(call => Catalog
                .Where(p => call.ArgAt<IReadOnlyCollection<int>>(0).Contains(p.Id)
                    || (p.Barcode is not null && call.ArgAt<IReadOnlyCollection<string>>(1).Contains(p.Barcode))
                    || call.ArgAt<IReadOnlyCollection<string>>(1).Any(code => p.PackagingByBarcode(code) is not null))
                .ToList());
        Base.Products.ListByIdsAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(call => Catalog.Where(p => call.ArgAt<IReadOnlyCollection<int>>(0).Contains(p.Id)).ToList());

        Caixa = CaixaAberto(3, userId: 1);
        CaixaDoUsuario2 = CaixaAberto(4, userId: 2);
        CashSessions.SumSalesAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(Vendas);
        Opcoes(askOpeningCash: true, countCashOnClose: true);

        Orders.When(r => r.Add(Arg.Any<Order>())).Do(c => Added.Add(c.Arg<Order>()));
        Orders.FindDetailAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(Detalhe());
    }

    public static Product Produto(int id, ProductType type, decimal? price, string? barcode = null)
    {
        var product = Product.Create($"Produto {id}", type, barcode: barcode).Value!;
        typeof(Product).GetProperty(nameof(Product.Id))!.SetValue(product, id);

        if (price is not null)
            product.AddSellingPrice(SellingPrice.Create(id, price.Value).Value!);

        return product;
    }

    public static ProductPackaging Embalagem(Product product, int id, string name, int units, string? barcode = null,
        decimal? price = null)
    {
        var packaging = ProductPackaging.Create(product.Id, name, units, barcode).Value!;
        typeof(ProductPackaging).GetProperty(nameof(ProductPackaging.Id))!.SetValue(packaging, id);

        if (price is not null)
            packaging.AddPrice(PackagingPrice.Create(id, price).Value!);

        var list = (List<ProductPackaging>)typeof(Product)
            .GetField("_packagings", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .GetValue(product)!;
        list.Add(packaging);
        return packaging;
    }

    public CashSession CaixaAberto(int id, int userId, int companyId = 1, decimal openingAmount = 100m)
    {
        var session = CashSession.Open(companyId, userId, openingAmount).Value!;
        typeof(CashSession).GetProperty(nameof(CashSession.Id))!.SetValue(session, id);
        CashSessions.FindOpenForUpdateAsync(userId, Arg.Any<CancellationToken>()).Returns(session);
        return session;
    }

    /// <summary>A opção geral; o cenário começa com as duas ligadas, como o caixa completo.</summary>
    public void Opcoes(bool askOpeningCash, bool countCashOnClose)
    {
        var general = new SystemOptions(null);
        general.Set(askOpeningCash, countCashOnClose);
        Options.FindAsync(Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns((general, (SystemOptions?)null));
    }

    public void SemCaixa(int userId)
        => CashSessions.FindOpenForUpdateAsync(userId, Arg.Any<CancellationToken>()).Returns((CashSession?)null);

    /// <summary>Pedido gravado (Id 5) com 2 unidades do produto 1: total 20,00.</summary>
    public Order PedidoGravado(bool aprovado = false)
    {
        var order = Order.Create(1, 1).Value!;
        typeof(Order).GetProperty(nameof(Order.Id))!.SetValue(order, 5);
        order.AddItem(1, 2m, 10m, 0m);

        if (aprovado)
            order.Checkout([new(OrderPaymentMethod.Pix, 20m)]);

        Orders.FindForUpdateAsync(5, Arg.Any<CancellationToken>()).Returns(order);
        return order;
    }

    /// <summary>Venda 5 do canal 7, já paga por Pix e sem caixa.</summary>
    public Order VendaDeCanal()
    {
        var order = Order.CreateForChannel(1, 1, channelId: 7, inboundOrderId: 70).Value!;
        typeof(Order).GetProperty(nameof(Order.Id))!.SetValue(order, 5);
        order.AddItem(1, 2m, 10m, 0m);
        order.Checkout([new(OrderPaymentMethod.Pix, 20m)]);
        Orders.FindForUpdateAsync(5, Arg.Any<CancellationToken>()).Returns(order);
        return order;
    }

    public static OrderDetail Detalhe() => new(
        new OrderSummary(5, 1, "Matriz", 1, "Carlos", 20m, OrderStatus.Approved, DateTime.UtcNow, null, null, null, null),
        [new OrderItemDetail(1, 1, "Produto 1", Barcode, 2m, 10m, 0m)],
        [new OrderPaymentDetail(1, OrderPaymentMethod.Cash, 20m, 50m)]);

    public static ILogger<T> Logger<T>() => Substitute.For<ILogger<T>>();

    public async Task DeveFalhar(Result<OrderResponse> result, ErrorType type)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(type, result.ErrorType);
        Assert.Empty(Added);
        Assert.Empty(Base.Stock.Movements);
        Assert.Empty(Caixa.Movements);
        Assert.Empty(CaixaDoUsuario2.Movements);
        await Base.NaoDeveSalvar();
    }

}
