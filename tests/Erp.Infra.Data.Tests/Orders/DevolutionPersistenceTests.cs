using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Infra.Data.Context;

namespace Erp.Infra.Data.Tests.Orders;

public sealed class DevolutionPersistenceTests
{
    // Porta inválida: qualquer acesso ao banco faria o teste falhar.
    private static ErpDbContext Contexto() => new(new DbContextOptionsBuilder<ErpDbContext>()
        .UseNpgsql("Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x")
        .Options);

    private static void Definir(object entity, string property, int value)
        => entity.GetType().GetProperty(property)!.SetValue(entity, value);

    /// <summary>Pedido aprovado como se tivesse sido carregado do banco.</summary>
    private static Order PedidoRastreado(ErpDbContext context)
    {
        var order = Order.Create(1, 1).Value!;
        order.AddItem(1, 2m, 10m, 0m);
        order.Checkout([new(OrderPaymentMethod.Pix, 20m)]);
        Definir(order, nameof(Order.Id), 5);
        var item = order.OrderItems.Single();
        Definir(item, nameof(OrderItem.Id), 7);
        Definir(item, nameof(OrderItem.OrderId), 5);
        var payment = order.OrderPayments.Single();
        Definir(payment, nameof(OrderPayment.Id), 8);
        Definir(payment, nameof(OrderPayment.OrderId), 5);
        context.Attach(order);
        return order;
    }

    [Fact]
    public void AddDevolution_PedidoRastreado_DevolucaoEItensDevemFicarComoAdded()
    {
        using var context = Contexto();
        var order = PedidoRastreado(context);

        var devolution = order.AddDevolution(2, 1, null, [new(7, 1m)]).Value!;
        context.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Added, context.Entry(devolution).State);
        Assert.Equal(EntityState.Added, context.Entry(devolution.DevolutionItems.Single()).State);
        Assert.Equal(EntityState.Modified, context.Entry(order).State);
        Assert.Equal(EntityState.Unchanged, context.Entry(order.OrderItems.Single()).State);
    }

    [Fact]
    public void Approve_DevolucaoRastreada_MovimentacaoNaoDeveReinserirADevolucao()
    {
        using var context = Contexto();
        var order = PedidoRastreado(context);
        var devolution = order.AddDevolution(2, 1, null, [new(7, 1m)]).Value!;
        context.ChangeTracker.DetectChanges();
        Definir(devolution, nameof(Devolution.Id), 9);
        var item = devolution.DevolutionItems.Single();
        Definir(item, nameof(DevolutionItem.Id), 10);
        Definir(item, nameof(DevolutionItem.DevolutionId), 9);
        context.ChangeTracker.AcceptAllChanges();

        devolution.Approve();
        var movement = StockMovement
            .CreateForDevolution(2, 1, 1, StockMovementType.Devolution, 1m, devolution).Value!;
        context.StockMovements.Add(movement);
        context.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Modified, context.Entry(devolution).State);
        Assert.Equal(EntityState.Modified, context.Entry(item).State);
        Assert.Equal(EntityState.Added, context.Entry(movement).State);
        Assert.Equal(9, movement.DevolutionId);
    }

    [Fact]
    public void Cancel_PedidoComDevolucaoRegistrada_DeveEnxergarADevolucao()
    {
        using var context = Contexto();
        var order = PedidoRastreado(context);
        var devolution = order.AddDevolution(2, 1, null, [new(7, 1m)]).Value!;
        context.ChangeTracker.DetectChanges();

        Assert.True(order.Cancel("Erro").IsFailure);
        Assert.True(devolution.Cancel().IsSuccess);
        Assert.True(order.Cancel("Erro").IsSuccess);
    }

    [Fact]
    public void Modelo_Devolucao_DeveMapearUsuarioReembolsoEEstoque()
    {
        using var context = Contexto();
        var model = context.GetService<IDesignTimeModel>().Model;
        var devolution = model.FindEntityType(typeof(Devolution))!;
        var item = model.FindEntityType(typeof(DevolutionItem))!;

        var user = devolution.GetForeignKeys().Single(k => k.PrincipalEntityType.ClrType == typeof(User));

        Assert.Equal(DeleteBehavior.NoAction, user.DeleteBehavior);
        Assert.Contains(devolution.GetIndexes(), i => i.GetDatabaseName() == "IX_Devolutions_UserId");
        Assert.Null(devolution.FindProperty(nameof(Devolution.RefundTotal)));
        Assert.Equal(18, item.FindProperty(nameof(DevolutionItem.RefundAmount))!.GetPrecision());
        Assert.Equal(2, item.FindProperty(nameof(DevolutionItem.RefundAmount))!.GetScale());
        Assert.NotNull(item.FindProperty(nameof(DevolutionItem.ReturnToStock)));
    }
}
