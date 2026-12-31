using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.DTOs.Responses;
using Erp.Application.Tests.Stocks;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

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
                    || (p.Barcode is not null && call.ArgAt<IReadOnlyCollection<string>>(1).Contains(p.Barcode)))
                .ToList());
        Base.Products.ListByIdsAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(call => Catalog.Where(p => call.ArgAt<IReadOnlyCollection<int>>(0).Contains(p.Id)).ToList());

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
        await Base.NaoDeveSalvar();
    }

}
