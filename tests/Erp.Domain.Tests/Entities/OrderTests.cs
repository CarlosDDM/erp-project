using System.Globalization;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Inputs;

namespace Erp.Domain.Tests.Entities;

public sealed class OrderTests
{
    private static decimal Decimal(string valor) => decimal.Parse(valor, CultureInfo.InvariantCulture);

    private static Order Pedido() => Order.Create(1, 2).Value!;

    /// <summary>Total de 20,00.</summary>
    private static Order PedidoComItem()
    {
        var order = Pedido();
        Assert.True(order.AddItem(1, 2m, 10m, 0m).IsSuccess);
        return order;
    }

    private static Order PedidoAprovado()
    {
        var order = PedidoComItem();
        Assert.True(order.Checkout([new(OrderPaymentMethod.Pix, 20m)]).IsSuccess);
        return order;
    }

    private static void DeveFalhar(Result result, ErrorType type = ErrorType.Validation)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(type, result.ErrorType);
    }

    [Fact]
    public void Create_OrderComDadosValidos_DeveCriarPedidoPendenteSemValor()
    {
        var start = DateTime.UtcNow;
        var result = Order.Create(1, 2);
        var finish = DateTime.UtcNow;

        Assert.True(result.IsSuccess);

        var order = result.Value!;
        Assert.Equal(1, order.CompanyId);
        Assert.Equal(2, order.UserId);
        Assert.Equal(0m, order.Amount);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.InRange(order.CreatedAt, start, finish);
        Assert.Null(order.UpdatedAt);
        Assert.Null(order.PaidAt);
        Assert.Null(order.CanceledAt);
        Assert.Empty(order.OrderItems);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_OrderComCompanyIdInvalido_DeveRetornarError(int companyId)
    {
        var result = Order.Create(companyId, 2);

        Assert.True(result.IsFailure);
        Assert.Equal("O Id da empresa não pode ser zerado ou negativo.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_OrderComUserIdInvalido_DeveRetornarError(int userId)
    {
        var result = Order.Create(1, userId);

        Assert.True(result.IsFailure);
        Assert.Equal("Informe um operador válido.", result.Error);
    }

    [Fact]
    public void AddItem_PedidoSemId_DeveSomarOTotal()
    {
        var order = Pedido();

        Assert.True(order.AddItem(1, 2m, 10m, 1m).IsSuccess);
        Assert.True(order.AddItem(2, 0.350m, 20.50m, 0m).IsSuccess);

        Assert.Equal(2, order.OrderItems.Count);
        Assert.Equal(26.18m, order.Amount);
        Assert.NotNull(order.UpdatedAt);
    }

    [Fact]
    public void AddItem_ProdutoRepetido_DeveSomarQuantidadeEDescontoMantendoOPreco()
    {
        var order = Pedido();
        order.AddItem(1, 2m, 10m, 1m);

        Assert.True(order.AddItem(1, 3m, 99m, 2m).IsSuccess);

        var item = Assert.Single(order.OrderItems);
        Assert.Equal(5m, item.Quantity);
        Assert.Equal(10m, item.UnitPrice);
        Assert.Equal(3m, item.Discount);
        Assert.Equal(47m, order.Amount);
    }

    [Theory]
    [InlineData("0", "10", "0")]
    [InlineData("-1", "10", "0")]
    [InlineData("0.0001", "10", "0")]
    [InlineData("1", "0", "0")]
    [InlineData("1", "-1", "0")]
    [InlineData("1", "10", "-1")]
    [InlineData("1", "10", "0.001")]
    [InlineData("1", "10", "10.01")]
    [InlineData("1000000000", "10", "0")]
    [InlineData("999999999", "999999999", "0")]
    public void AddItem_ValoresInvalidos_NaoDeveAlterarOPedido(string quantidade, string preco, string desconto)
    {
        var order = Pedido();

        DeveFalhar(order.AddItem(1, Decimal(quantidade), Decimal(preco), Decimal(desconto)));

        Assert.Empty(order.OrderItems);
        Assert.Equal(0m, order.Amount);
    }

    [Fact]
    public void AddItem_AcrescimoNegativoEmLinhaExistente_DeveFalhar()
    {
        var order = PedidoComItem();

        DeveFalhar(order.AddItem(1, -1m, 10m, 0m));

        Assert.Equal(20m, order.Amount);
    }

    [Fact]
    public void UpdateItem_DeveRecalcularOTotal()
    {
        var order = PedidoComItem();

        Assert.True(order.UpdateItem(1, 5m, 4m).IsSuccess);

        Assert.Equal(46m, order.Amount);
    }

    [Fact]
    public void UpdateItem_DescontoAcimaDoValor_DeveFalharSemAlterar()
    {
        var order = PedidoComItem();

        DeveFalhar(order.UpdateItem(1, 1m, 11m));

        Assert.Equal(2m, Assert.Single(order.OrderItems).Quantity);
        Assert.Equal(20m, order.Amount);
    }

    [Fact]
    public void RemoveItem_DeveRecalcularOTotal()
    {
        var order = PedidoComItem();

        Assert.True(order.RemoveItem(1).IsSuccess);

        Assert.Empty(order.OrderItems);
        Assert.Equal(0m, order.Amount);
    }

    [Fact]
    public void Item_ProdutoForaDoPedido_DeveRetornarNotFound()
    {
        var order = PedidoComItem();

        DeveFalhar(order.UpdateItem(9, 1m, 0m), ErrorType.NotFound);
        DeveFalhar(order.RemoveItem(9), ErrorType.NotFound);
    }

    [Fact]
    public void Itens_PedidoNaoPendente_DeveRetornarConflict()
    {
        var order = PedidoAprovado();

        DeveFalhar(order.AddItem(2, 1m, 1m, 0m), ErrorType.Conflict);
        DeveFalhar(order.UpdateItem(1, 1m, 0m), ErrorType.Conflict);
        DeveFalhar(order.RemoveItem(1), ErrorType.Conflict);
        DeveFalhar(order.Checkout([new(OrderPaymentMethod.Pix, 20m)]), ErrorType.Conflict);
    }

    [Fact]
    public void Checkout_DinheiroComTroco_DeveGravarOLiquidoEAprovar()
    {
        var order = PedidoComItem();

        var result = order.Checkout([new(OrderPaymentMethod.DebitCard, 5m), new(OrderPaymentMethod.Cash, 50m)]);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(OrderStatus.Approved, order.Status);
        Assert.NotNull(order.PaidAt);
        Assert.Equal([5m, 15m], order.OrderPayments.Select(p => p.Amount));
        Assert.Equal([5m, 50m], order.OrderPayments.Select(p => p.ReceivedAmount));
        Assert.Equal(35m, order.OrderPayments.Sum(p => p.Change));
        Assert.Equal(order.Amount, order.OrderPayments.Sum(p => p.Amount));
    }

    [Theory]
    [InlineData("19.99", null)]
    [InlineData("20.01", null)]
    [InlineData("0", "20")]
    [InlineData("-1", "25")]
    [InlineData("10.001", "10")]
    [InlineData("20", "5")]
    public void Checkout_PagamentosInvalidos_DeveFalharEContinuarPendente(string cartao, string? dinheiro)
    {
        var order = PedidoComItem();
        var payments = new List<PaymentInput> { new(OrderPaymentMethod.CreditCard, Decimal(cartao)) };

        if (dinheiro is not null)
            payments.Add(new(OrderPaymentMethod.Cash, Decimal(dinheiro)));

        DeveFalhar(order.Checkout(payments));

        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Empty(order.OrderPayments);
        Assert.Null(order.PaidAt);
    }

    [Fact]
    public void Checkout_DoisPagamentosEmDinheiro_DeveFalhar()
        => DeveFalhar(PedidoComItem().Checkout([new(OrderPaymentMethod.Cash, 10m), new(OrderPaymentMethod.Cash, 10m)]));

    [Fact]
    public void Checkout_SemPagamentoOuFormaInvalida_DeveFalhar()
    {
        DeveFalhar(PedidoComItem().Checkout([]));
        DeveFalhar(PedidoComItem().Checkout([new((OrderPaymentMethod)99, 20m)]));
    }

    [Fact]
    public void Checkout_SemItensOuTotalZerado_DeveFalhar()
    {
        DeveFalhar(Pedido().Checkout([new(OrderPaymentMethod.Cash, 10m)]));

        var free = Pedido();
        free.AddItem(1, 1m, 10m, 10m);
        DeveFalhar(free.Checkout([new(OrderPaymentMethod.Cash, 10m)]));
    }

    [Fact]
    public void Cancel_PedidoPendenteOuAprovado_DeveRegistrarMotivo()
    {
        foreach (var order in new[] { PedidoComItem(), PedidoAprovado() })
        {
            Assert.True(order.Cancel("Desistência").IsSuccess);
            Assert.Equal(OrderStatus.Canceled, order.Status);
            Assert.Equal("Desistência", order.CancelReason);
            Assert.NotNull(order.CanceledAt);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Cancel_SemMotivo_DeveFalhar(string motivo)
        => DeveFalhar(PedidoComItem().Cancel(motivo));

    [Fact]
    public void Cancel_MotivoLongo_DeveFalhar()
        => DeveFalhar(PedidoComItem().Cancel(new string('a', 501)));

    [Fact]
    public void Cancel_PedidoJaCancelado_DeveRetornarConflict()
    {
        var order = PedidoComItem();
        order.Cancel("Erro");

        DeveFalhar(order.Cancel("Erro"), ErrorType.Conflict);
    }

    [Theory]
    [InlineData(DevolutionItemStatus.Pending, false)]
    [InlineData(DevolutionItemStatus.Approved, false)]
    [InlineData(DevolutionItemStatus.Canceled, true)]
    public void Cancel_PedidoComDevolucao_SoPermiteSeTodosOsItensCancelados(DevolutionItemStatus status, bool permitido)
    {
        var order = PedidoAprovado();
        var devolution = Devolution.Create(1, 1, 1).Value!;
        var item = DevolutionItem.Create(1, 1, 1m).Value!;
        typeof(DevolutionItem).GetProperty(nameof(DevolutionItem.Status))!.SetValue(item, status);
        Lista<DevolutionItem>(devolution, "_devolutionItems").Add(item);
        Lista<Devolution>(order, "_devolutions").Add(devolution);

        var result = order.Cancel("Erro");

        Assert.Equal(permitido, result.IsSuccess);

        if (!permitido)
            DeveFalhar(result, ErrorType.Conflict);
    }

    private static List<T> Lista<T>(object owner, string field) => (List<T>)owner.GetType()
        .GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
        .GetValue(owner)!;
}
