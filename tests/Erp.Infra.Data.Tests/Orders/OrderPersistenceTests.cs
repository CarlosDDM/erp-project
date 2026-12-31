using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Infra.Data.Context;

namespace Erp.Infra.Data.Tests.Orders;

public sealed class OrderPersistenceTests
{
    // Porta inválida: qualquer acesso ao banco faria o teste falhar.
    private static ErpDbContext Contexto() => new(new DbContextOptionsBuilder<ErpDbContext>()
        .UseNpgsql("Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x")
        .Options);

    private static void Definir(object entity, string property, int value)
        => entity.GetType().GetProperty(property)!.SetValue(entity, value);

    /// <summary>Pedido como se tivesse sido carregado do banco, com um item.</summary>
    private static Order PedidoRastreado(ErpDbContext context)
    {
        var order = Order.Create(1, 1).Value!;
        order.AddItem(1, 2m, 10m, 0m);
        Definir(order, nameof(Order.Id), 5);
        var item = order.OrderItems.Single();
        Definir(item, nameof(OrderItem.Id), 7);
        Definir(item, nameof(OrderItem.OrderId), 5);
        context.Attach(order);
        return order;
    }

    [Fact]
    public void RemoveItem_PedidoRastreado_DeveApagarALinha()
    {
        using var context = Contexto();
        var order = PedidoRastreado(context);
        var item = order.OrderItems.Single();

        Assert.True(order.RemoveItem(1).IsSuccess);
        context.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Deleted, context.Entry(item).State);
        Assert.Equal(EntityState.Modified, context.Entry(order).State);
    }

    [Fact]
    public void AddItemECheckout_PedidoRastreado_DevemFicarComoAdded()
    {
        using var context = Contexto();
        var order = PedidoRastreado(context);

        order.AddItem(2, 1m, 5m, 0m);
        order.Checkout([new(OrderPaymentMethod.Cash, 30m)]);
        context.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Added, context.Entry(order.OrderItems.Single(i => i.ProductId == 2)).State);
        Assert.Equal(EntityState.Added, context.Entry(order.OrderPayments.Single()).State);
        Assert.Equal(EntityState.Unchanged, context.Entry(order.OrderItems.Single(i => i.ProductId == 1)).State);
    }

    [Fact]
    public void Add_PedidoNovoComItens_DeveFicarTudoComoAdded()
    {
        using var context = Contexto();
        var order = Order.Create(1, 1).Value!;
        order.AddItem(1, 1m, 10m, 0m);
        order.AddItem(2, 1m, 10m, 0m);

        context.Orders.Add(order);

        Assert.All(order.OrderItems, i => Assert.Equal(EntityState.Added, context.Entry(i).State));
    }

    [Fact]
    public void Modelo_ItensDoPedido_NaoDevemTerCascataNoBancoEProdutoDeveSerUnico()
    {
        using var context = Contexto();
        var item = context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(OrderItem))!;

        var foreignKey = item.GetForeignKeys().Single(k => k.PrincipalEntityType.ClrType == typeof(Order));
        var index = item.GetIndexes().Single(i => i.GetDatabaseName() == "IX_OrderItems_OrderId_ProductId");

        Assert.Equal(ReferentialAction.NoAction,
            (ReferentialAction)foreignKey.GetMappedConstraints().Single().OnDeleteAction);
        Assert.True(index.IsUnique);
        Assert.Equal(["OrderId", "ProductId"], index.Properties.Select(p => p.Name));
        Assert.Null(item.FindProperty(nameof(OrderItem.Total)));
    }
}
