using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Infra.Data.Context;

namespace Erp.Infra.Data.Tests.Orders;

public sealed class CashSessionPersistenceTests
{
    // Porta inválida: qualquer acesso ao banco faria o teste falhar.
    private static ErpDbContext Contexto() => new(new DbContextOptionsBuilder<ErpDbContext>()
        .UseNpgsql("Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x")
        .Options);

    private static CashSession CaixaRastreado(ErpDbContext context)
    {
        var session = CashSession.Open(1, 1, 100m).Value!;
        typeof(CashSession).GetProperty(nameof(CashSession.Id))!.SetValue(session, 3);
        context.Attach(session);
        return session;
    }

    [Fact]
    public void MovimentacoesEFechamento_CaixaRastreado_DevemFicarComoAdded()
    {
        using var context = Contexto();
        var session = CaixaRastreado(context);

        session.Supply(1, 10m, "Troco");
        session.Close(1, [new(OrderPaymentMethod.Cash, 110m)], null, new Dictionary<OrderPaymentMethod, decimal>());
        context.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Added, context.Entry(session.Movements.Single()).State);
        Assert.All(session.Closings, c => Assert.Equal(EntityState.Added, context.Entry(c).State));
        Assert.Equal(EntityState.Modified, context.Entry(session).State);
    }

    [Fact]
    public void RegisterSale_CaixaAbertoNaMesmaGravacao_LigaAVendaAoCaixaNovo()
    {
        using var context = Contexto();
        var session = CashSession.OpenAutomatically(1, 1, countsOnClose: false).Value!;
        context.Add(session);
        var order = Order.Create(1, 1).Value!;
        order.AddItem(1, 1m, 10m, 0m);
        typeof(Order).GetProperty(nameof(Order.Id))!.SetValue(order, 5);
        context.Attach(order);

        order.Checkout([new(OrderPaymentMethod.Pix, 10m)]);
        Assert.True(session.RegisterSale(order).IsSuccess);
        context.ChangeTracker.DetectChanges();

        // O número do caixa ainda não existe: a venda aponta para o mesmo valor provisório dele.
        Assert.Equal(context.Entry(session).Property(s => s.Id).CurrentValue,
            context.Entry(order).Property(o => o.CashSessionId).CurrentValue);
    }

    [Fact]
    public void RegisterSale_CaixaEPedidoRastreados_DevemFicarComoModified()
    {
        using var context = Contexto();
        var session = CaixaRastreado(context);
        var order = Order.Create(1, 1).Value!;
        order.AddItem(1, 1m, 10m, 0m);
        typeof(Order).GetProperty(nameof(Order.Id))!.SetValue(order, 5);
        var item = order.OrderItems.Single();
        typeof(OrderItem).GetProperty(nameof(OrderItem.Id))!.SetValue(item, 7);
        typeof(OrderItem).GetProperty(nameof(OrderItem.OrderId))!.SetValue(item, 5);
        context.Attach(order);

        order.Checkout([new(OrderPaymentMethod.Pix, 10m)]);
        Assert.True(session.RegisterSale(order).IsSuccess);
        context.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Modified, context.Entry(session).State);
        Assert.True(context.Entry(order).Property(o => o.CashSessionId).IsModified);
    }

    [Fact]
    public void Modelo_Caixa_DeveTerTokenIndicesEChavesSemCascata()
    {
        using var context = Contexto();
        var model = context.GetService<IDesignTimeModel>().Model;
        var session = model.FindEntityType(typeof(CashSession))!;
        var movement = model.FindEntityType(typeof(CashMovement))!;
        var closing = model.FindEntityType(typeof(CashClosing))!;
        var script = context.Database.GenerateCreateScript();

        Assert.True(session.FindProperty("Version")!.IsConcurrencyToken);
        Assert.Contains("""CREATE UNIQUE INDEX "IX_CashSessions_UserId_Open" ON "CashSessions" ("UserId") WHERE "Status" = 'Open';""",
            script);
        Assert.Contains(session.GetIndexes(), i => i.GetDatabaseName() == "IX_CashSessions_CompanyId_OpenedAt");
        Assert.Contains(movement.GetIndexes(), i => i.GetDatabaseName() == "IX_CashMovements_CashSessionId");
        Assert.Contains(model.FindEntityType(typeof(Order))!.GetIndexes(), i => i.GetDatabaseName() == "IX_Orders_CashSessionId");
        Assert.True(closing.GetIndexes().Single(i => i.Properties.Count == 2).IsUnique);
        Assert.Null(closing.FindProperty(nameof(CashClosing.Difference)));
        Assert.All(new[] { session, movement, closing }.SelectMany(e => e.GetForeignKeys()),
            k => Assert.Equal(DeleteBehavior.NoAction, k.DeleteBehavior));
    }
}
