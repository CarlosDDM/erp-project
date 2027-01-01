using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Domain.Tests.Entities;

/// <summary>O caixa sem dinheiro informado na abertura e sem contagem no fechamento.</summary>
public sealed class CashOptionsTests
{
    private static readonly Dictionary<OrderPaymentMethod, decimal> SemVendas = [];

    private static Dictionary<OrderPaymentMethod, decimal> Vendas(decimal cash = 0, decimal pix = 0)
        => new() { [OrderPaymentMethod.Cash] = cash, [OrderPaymentMethod.Pix] = pix };

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Sangria_SoERecusadaQuandoSeSabeQuantoHaNaGaveta(bool informouAbertura, bool conta)
    {
        var session = informouAbertura
            ? CashSession.Open(1, 1, 10m, conta).Value!
            : CashSession.OpenAutomatically(1, 1, conta).Value!;

        var result = session.Withdraw(1, 500m, "Cofre", SemVendas);

        Assert.Equal(informouAbertura && conta, result.IsFailure);
        Assert.Equal(informouAbertura, session.OpeningKnown);
        Assert.Equal(conta, session.CountsOnClose);
    }

    [Fact]
    public void Fechamento_SemContagem_GuardaOTotalRecebidoSemDiferenca()
    {
        var session = CashSession.Open(1, 1, 100m, countsOnClose: false).Value!;
        session.Supply(1, 50m, "Troco");
        session.Withdraw(1, 500m, "Cofre", SemVendas);

        // O que o cliente contar é ignorado.
        var result = session.Close(1, [new(OrderPaymentMethod.Cash, 1m)], null, Vendas(cash: 30m, pix: 12m));

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(
            [(OrderPaymentMethod.Cash, 30m), (OrderPaymentMethod.Pix, 12m)],
            session.Closings.OrderBy(c => c.PaymentMethod.ToString()).Select(c => (c.PaymentMethod, c.Expected!.Value)));
        Assert.All(session.Closings, c => Assert.Null(c.Counted));
        Assert.All(session.Closings, c => Assert.Null(c.Difference));
    }

    [Fact]
    public void Fechamento_SemContagemNemVendas_NaoGuardaLinhas()
    {
        var session = CashSession.OpenAutomatically(1, 1, countsOnClose: false).Value!;

        Assert.True(session.Close(1, [], null, SemVendas).IsSuccess);
        Assert.Empty(session.Closings);
    }

    [Fact]
    public void Fechamento_ContandoSemAbertura_ComparaSoOQueNaoEDinheiro()
    {
        var session = CashSession.OpenAutomatically(1, 1, countsOnClose: true).Value!;

        var result = session.Close(1, [new(OrderPaymentMethod.Cash, 80m), new(OrderPaymentMethod.Pix, 10m)], null,
            Vendas(cash: 30m, pix: 12m));

        Assert.True(result.IsSuccess, result.Error);
        var cash = session.Closings.Single(c => c.PaymentMethod == OrderPaymentMethod.Cash);
        Assert.Equal(((decimal?)null, (decimal?)80m, (decimal?)null), (cash.Expected, cash.Counted, cash.Difference));
        Assert.Equal(-2m, session.Closings.Single(c => c.PaymentMethod == OrderPaymentMethod.Pix).Difference);
        // Débito e crédito sem venda nem contagem não viram "conferido".
        Assert.Equal(2, session.Closings.Count);
    }

    [Fact]
    public void Fechamento_ContandoSemAbertura_AindaExigeAsOutrasFormas()
    {
        var session = CashSession.OpenAutomatically(1, 1, countsOnClose: true).Value!;

        Assert.True(session.Close(1, [], null, Vendas(cash: 30m, pix: 12m)).IsFailure);
        Assert.True(session.Close(1, [new(OrderPaymentMethod.Pix, 12m)], null, Vendas(cash: 30m, pix: 12m)).IsSuccess);
    }

    [Theory]
    [InlineData(null, null, null, null, false, false)]
    [InlineData(true, true, null, null, true, true)]
    [InlineData(true, true, false, null, false, true)]
    [InlineData(null, false, true, true, true, true)]
    [InlineData(true, false, null, false, true, false)]
    public void Opcoes_ALojaHerdaDaGeralEDoPadrao(bool? askAll, bool? countAll, bool? askStore, bool? countStore,
        bool ask, bool count)
    {
        var general = new SystemOptions(null);
        general.Set(askAll, countAll);
        var store = new SystemOptions(1);
        store.Set(askStore, countStore);

        Assert.Equal(new CashRules(ask, count), CashRules.Resolve(general, store));
    }
}
