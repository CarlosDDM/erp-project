using System.Globalization;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Domain.Tests.Entities;

public sealed class OrderDevolutionTests
{
    private static decimal Decimal(string valor) => decimal.Parse(valor, CultureInfo.InvariantCulture);

    private static void Definir(object entity, string property, int value)
        => entity.GetType().GetProperty(property)!.SetValue(entity, value);

    /// <summary>Pedido aprovado sem Id. Linha 11: 3 un. de 10,00 com 20,00 de desconto (total 10,00). Linha 12: 2 un. de 5,00.</summary>
    private static Order Pedido(bool aprovado = true)
    {
        var order = Order.Create(1, 1).Value!;
        order.AddItem(1, 3m, 10m, 20m);
        order.AddItem(2, 2m, 5m, 0m);
        Definir(order.OrderItems.First(), nameof(OrderItem.Id), 11);
        Definir(order.OrderItems.Last(), nameof(OrderItem.Id), 12);

        if (aprovado)
            Assert.True(order.Checkout([new(OrderPaymentMethod.Pix, 20m)]).IsSuccess);

        return order;
    }

    private static Result<Devolution> Devolver(Order order, decimal quantidade, int orderItemId = 11)
        => order.AddDevolution(2, 3, "Defeito", [new(orderItemId, quantidade)]);

    private static void DefinirIds(Devolution devolution)
    {
        var id = 100;

        foreach (var item in devolution.DevolutionItems)
            Definir(item, nameof(DevolutionItem.Id), ++id);
    }

    private static Devolution DoisItens()
    {
        var devolution = Pedido().AddDevolution(2, 3, null, [new(11, 1m), new(12, 1m, false)]).Value!;
        DefinirIds(devolution);
        return devolution;
    }

    [Fact]
    public void AddDevolution_PedidoAprovado_DeveRegistrarPendenteEAtualizarPedido()
    {
        var order = Pedido();
        var anterior = order.UpdatedAt;
        var start = DateTime.UtcNow;

        var result = order.AddDevolution(2, 3, "Defeito", [new(11, 1m), new(12, 2m, false)]);

        Assert.True(result.IsSuccess, result.Error);
        var devolution = result.Value!;
        Assert.Same(devolution, Assert.Single(order.Devolutions));
        Assert.Equal(2, devolution.CompanyId);
        Assert.Equal(3, devolution.UserId);
        Assert.Equal(0, devolution.RefundTotal);
        Assert.All(devolution.DevolutionItems, i => Assert.Equal(DevolutionItemStatus.Pending, i.Status));
        Assert.Equal([true, false], devolution.DevolutionItems.Select(i => i.ReturnToStock));
        Assert.Equal([3.33m, 10m], devolution.DevolutionItems.Select(i => i.RefundAmount));
        Assert.True(order.UpdatedAt >= start && order.UpdatedAt >= anterior);
    }

    [Theory]
    [InlineData("1", "1", "1", "3.33", "3.34", "3.33")]
    [InlineData("0.001", "2", "0.999", "0.00", "6.67", "3.33")]
    public void AddDevolution_LinhaEmPartes_DeveSomarExatamenteOTotalDaLinha(string q1, string q2, string q3,
        string r1, string r2, string r3)
    {
        var order = Pedido();

        var refunds = new[] { q1, q2, q3 }
            .Select(q => Devolver(order, Decimal(q)).Value!.DevolutionItems.Single().RefundAmount)
            .ToList();

        Assert.Equal([Decimal(r1), Decimal(r2), Decimal(r3)], refunds);
        Assert.Equal(10m, refunds.Sum());
    }

    [Fact]
    public void AddDevolution_DepoisDeCancelarUmaParte_DeveContinuarSomandoOTotalDaLinha()
    {
        var order = Pedido();
        var primeira = Devolver(order, 1m).Value!;
        var segunda = Devolver(order, 1m).Value!;
        Assert.True(primeira.Cancel().IsSuccess);

        var resto = Devolver(order, 2m).Value!;

        Assert.Equal(10m,
            segunda.DevolutionItems.Single().RefundAmount + resto.DevolutionItems.Single().RefundAmount);
    }

    [Fact]
    public void AddDevolution_AcimaDoQueResta_DeveRetornarConflictInformandoORestante()
    {
        var order = Pedido();
        Devolver(order, 2.5m);
        var anterior = order.UpdatedAt;

        var result = Devolver(order, 0.501m);

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        Assert.Contains(0.5m.ToString("0.###"), result.Error);
        Assert.Single(order.Devolutions);
        Assert.Equal(anterior, order.UpdatedAt);
    }

    [Fact]
    public void AddDevolution_PedidoNaoAprovado_DeveRetornarConflict()
    {
        Assert.Equal(ErrorType.Conflict, Devolver(Pedido(aprovado: false), 1m).ErrorType);

        var cancelado = Pedido();
        cancelado.Cancel("Erro");

        Assert.Equal(ErrorType.Conflict, Devolver(cancelado, 1m).ErrorType);
    }

    [Fact]
    public void AddDevolution_SemItensOuRepetidoOuDeOutroPedido_DeveFalharSemAlterar()
    {
        var order = Pedido();

        Assert.Equal(ErrorType.Validation, order.AddDevolution(2, 3, null, []).ErrorType);
        Assert.Equal(ErrorType.Validation, order.AddDevolution(2, 3, null, [new(11, 1m), new(11, 1m)]).ErrorType);
        Assert.Equal(ErrorType.NotFound, order.AddDevolution(2, 3, null, [new(11, 1m), new(99, 1m)]).ErrorType);
        Assert.Empty(order.Devolutions);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("0.0001")]
    public void AddDevolution_QuantidadeInvalida_DeveRetornarValidation(string quantidade)
        => Assert.Equal(ErrorType.Validation, Devolver(Pedido(), Decimal(quantidade)).ErrorType);

    [Theory]
    [InlineData(0, 3)]
    [InlineData(2, 0)]
    public void AddDevolution_EmpresaOuUsuarioInvalido_DeveRetornarValidation(int companyId, int userId)
        => Assert.True(Pedido().AddDevolution(companyId, userId, null, [new(11, 1m)]).IsFailure);

    [Fact]
    public void Approve_SemIds_DeveAprovarTodosOsPendentesESomarReembolso()
    {
        var devolution = DoisItens();

        var result = devolution.Approve();

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(2, result.Value!.Count);
        Assert.Equal(8.33m, devolution.RefundTotal);
        Assert.NotNull(devolution.UpdatedAt);
    }

    [Fact]
    public void Approve_ComIds_DeveAprovarApenasOsInformadosECancelarOResto()
    {
        var devolution = DoisItens();

        Assert.Single(devolution.Approve([102]).Value!);
        Assert.Equal(5m, devolution.RefundTotal);
        Assert.Single(devolution.Cancel().Value!);
        Assert.Equal([DevolutionItemStatus.Canceled, DevolutionItemStatus.Approved],
            devolution.DevolutionItems.Select(i => i.Status));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ApproveOuCancel_IdDesconhecidoOuNaoPendente_NaoDeveAlterarNada(bool aprovar)
    {
        var devolution = DoisItens();
        devolution.Approve([101]);
        var anterior = devolution.UpdatedAt;
        Func<int[]?, Result> acao = ids => aprovar ? devolution.Approve(ids) : devolution.Cancel(ids);

        Assert.Equal(ErrorType.NotFound, acao([102, 999]).ErrorType);
        Assert.Equal(ErrorType.Conflict, acao([102, 101]).ErrorType);
        Assert.Equal(ErrorType.Validation, acao([]).ErrorType);
        Assert.Equal(DevolutionItemStatus.Pending, devolution.DevolutionItems.Last().Status);
        Assert.Equal(anterior, devolution.UpdatedAt);
    }

    [Fact]
    public void Approve_SemItensPendentes_DeveRetornarConflict()
    {
        var devolution = DoisItens();
        devolution.Cancel();

        Assert.Equal(ErrorType.Conflict, devolution.Approve().ErrorType);
    }
}
