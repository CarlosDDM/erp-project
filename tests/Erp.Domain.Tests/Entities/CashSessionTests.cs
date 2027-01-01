using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Domain.Tests.Entities;

public sealed class CashSessionTests
{
    private static readonly Dictionary<OrderPaymentMethod, decimal> SemVendas = [];

    private static CashSession Caixa(decimal openingAmount = 100m) => CashSession.Open(1, 1, openingAmount).Value!;

    private static Order Venda(int companyId = 1, int userId = 1)
    {
        var order = Order.Create(companyId, userId).Value!;
        order.AddItem(1, 2m, 10m, 0m);
        Assert.True(order.Checkout([new(OrderPaymentMethod.Pix, 5m), new(OrderPaymentMethod.Cash, 20m)]).IsSuccess);
        return order;
    }

    private static void DeveFalhar(Result result, ErrorType type = ErrorType.Validation)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(type, result.ErrorType);
    }

    [Fact]
    public void Open_DadosValidos_DeveNascerAberto()
    {
        var session = Caixa(0m);

        Assert.Equal(CashSessionStatus.Open, session.Status);
        Assert.Null(session.ClosedAt);
    }

    [Theory]
    [InlineData(0, 1, "10")]
    [InlineData(1, 0, "10")]
    [InlineData(1, 1, "-0.01")]
    [InlineData(1, 1, "1.001")]
    public void Open_DadosInvalidos_DeveFalhar(int companyId, int userId, string amount)
        => DeveFalhar(CashSession.Open(companyId, userId,
            decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void RegisterSale_VendaFinalizada_DeveVincularETocarASessao()
    {
        var session = Caixa();
        var order = Venda();

        Assert.True(session.RegisterSale(order).IsSuccess);
        Assert.Equal(session.Id, order.CashSessionId);
        Assert.NotNull(session.UpdatedAt);
    }

    [Fact]
    public void RegisterSale_PedidoPendenteOuDeOutraEmpresaOuUsuario_DeveRetornarConflict()
    {
        var session = Caixa();

        DeveFalhar(session.RegisterSale(Order.Create(1, 1).Value!), ErrorType.Conflict);
        DeveFalhar(session.RegisterSale(Venda(companyId: 2)), ErrorType.Conflict);
        DeveFalhar(session.RegisterSale(Venda(userId: 2)), ErrorType.Conflict);
        Assert.Null(session.UpdatedAt);
    }

    [Fact]
    public void CalculateExpected_DeveSomarAberturaVendasEMovimentacoesSemContarEmDobro()
    {
        var session = Caixa();
        var sales = new Dictionary<OrderPaymentMethod, decimal>
        {
            [OrderPaymentMethod.Cash] = 15m,
            [OrderPaymentMethod.Pix] = 5m
        };
        Assert.True(session.Supply(1, 50m, "Troco").IsSuccess);
        Assert.True(session.Withdraw(1, 30m, "Cofre", sales).IsSuccess);
        Assert.True(session.RegisterSaleCancellation(1, Venda(), sales).IsSuccess);

        var expected = session.CalculateExpected(sales);

        Assert.Equal(120m, expected[OrderPaymentMethod.Cash]);
        Assert.Equal(0m, expected[OrderPaymentMethod.Pix]);
        Assert.Equal(0m, expected[OrderPaymentMethod.CreditCard]);
        Assert.Equal(0m, expected[OrderPaymentMethod.DebitCard]);
    }

    [Fact]
    public void Withdraw_MaiorQueODinheiroEsperado_DeveRetornarConflictSemRevelarOSaldo()
    {
        var session = Caixa(123.45m);

        var result = session.Withdraw(1, 123.46m, "Cofre", SemVendas);

        DeveFalhar(result, ErrorType.Conflict);
        Assert.DoesNotContain("123", result.Error);
        Assert.Empty(session.Movements);
        Assert.True(session.Withdraw(1, 123.45m, "Cofre", SemVendas).IsSuccess);
    }

    [Theory]
    [InlineData("0", "Troco")]
    [InlineData("-1", "Troco")]
    [InlineData("1.001", "Troco")]
    [InlineData("1", " ")]
    public void Supply_DadosInvalidos_DeveFalhar(string amount, string reason)
    {
        var session = Caixa();

        DeveFalhar(session.Supply(1, decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture), reason));
        Assert.Empty(session.Movements);
    }

    [Fact]
    public void RegisterRefund_OperadorOuEmpresaDiferentes_DeveRetornarConflict()
    {
        var session = Caixa();
        var devolution = Devolution.Create(5, 2, 1).Value!;

        DeveFalhar(session.RegisterRefund(1, devolution, OrderPaymentMethod.Pix, 10m, SemVendas), ErrorType.Conflict);
        DeveFalhar(session.RegisterRefund(2, Devolution.Create(5, 1, 2).Value!, OrderPaymentMethod.Pix, 10m, SemVendas),
            ErrorType.Conflict);
    }

    [Fact]
    public void Close_ContagemComDiferenca_DeveGravarTodasAsFormas()
    {
        var session = Caixa();

        var result = session.Close(2, [new(OrderPaymentMethod.Cash, 90m)], "Faltou", SemVendas);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(CashSessionStatus.Closed, session.Status);
        Assert.Equal(2, session.ClosedByUserId);
        Assert.Equal(session.UpdatedAt, session.ClosedAt);
        Assert.Equal(4, session.Closings.Count);
        Assert.Equal(-10m, session.Closings.Sum(c => c.Difference));
        Assert.Equal(0m, session.Closings.Single(c => c.PaymentMethod == OrderPaymentMethod.Pix).Counted);
    }

    [Fact]
    public void Close_FormaComValorEsperadoNaoInformada_DeveCitarSoAForma()
    {
        var session = Caixa(77m);
        var sales = new Dictionary<OrderPaymentMethod, decimal> { [OrderPaymentMethod.Pix] = 33m };

        var result = session.Close(1, [], null, sales);

        DeveFalhar(result);
        Assert.Contains("Pix", result.Error);
        Assert.Contains("Cash", result.Error);
        Assert.DoesNotContain("77", result.Error);
        Assert.DoesNotContain("33", result.Error);
        Assert.Equal(CashSessionStatus.Open, session.Status);
        Assert.Empty(session.Closings);
    }

    [Fact]
    public void Close_ContagemInvalida_DeveFalhar()
    {
        var session = Caixa();

        DeveFalhar(session.Close(1, [new(OrderPaymentMethod.Cash, 1m), new(OrderPaymentMethod.Cash, 1m)], null, SemVendas));
        DeveFalhar(session.Close(1, [new(OrderPaymentMethod.Cash, -1m)], null, SemVendas));
        DeveFalhar(session.Close(1, [new(OrderPaymentMethod.Cash, 1.001m)], null, SemVendas));
        DeveFalhar(session.Close(1, [new((OrderPaymentMethod)99, 1m)], null, SemVendas));
        DeveFalhar(session.Close(1, [new(OrderPaymentMethod.Cash, 1m)], new string('a', 501), SemVendas));
    }

    [Fact]
    public void CaixaFechado_QualquerOperacao_DeveRetornarConflict()
    {
        var session = Caixa();
        session.Close(1, [new(OrderPaymentMethod.Cash, 100m)], null, SemVendas);

        DeveFalhar(session.RegisterSale(Venda()), ErrorType.Conflict);
        DeveFalhar(session.Supply(1, 1m, "Troco"), ErrorType.Conflict);
        DeveFalhar(session.Withdraw(1, 1m, "Cofre", SemVendas), ErrorType.Conflict);
        DeveFalhar(session.RegisterSaleCancellation(1, Venda(), SemVendas), ErrorType.Conflict);
        DeveFalhar(session.RegisterRefund(1, Devolution.Create(5, 1, 1).Value!, OrderPaymentMethod.Pix, 1m, SemVendas),
            ErrorType.Conflict);
        DeveFalhar(session.Close(1, [], null, SemVendas), ErrorType.Conflict);
    }
}
