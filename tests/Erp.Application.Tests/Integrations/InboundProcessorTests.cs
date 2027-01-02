using NSubstitute;
using Erp.Application.Integrations;
using Erp.Application.Interfaces;
using Erp.Application.Tests.Orders;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Inputs;
using Erp.Domain.Interfaces;

namespace Erp.Application.Tests.Integrations;

/// <summary>Produto 1 (unidade, R$ 10,00, código 7890000000017) e produto 2 (Kg, R$ 20,50), 10 de cada.</summary>
public sealed class InboundProcessorTests
{
    private readonly OrderScenario _scenario = new();
    private readonly IInboundOrderRepository _inbounds = Substitute.For<IInboundOrderRepository>();
    private readonly ISalesChannelRepository _channels = Substitute.For<ISalesChannelRepository>();

    private SalesChannel Canal(ChannelType type = ChannelType.Ecommerce)
    {
        var channel = SalesChannel.Create("Site", type, 1, 1, new string('a', 32)).Value!;
        typeof(SalesChannel).GetProperty(nameof(SalesChannel.Id))!.SetValue(channel, 7);
        channel.SetPayments([new("pix", OrderPaymentMethod.Pix)]);
        _channels.FindForUpdateAsync(7, Arg.Any<CancellationToken>()).Returns(channel);
        return channel;
    }

    private static IncomingItem Item(decimal quantity = 2, decimal price = 10, decimal discount = 0,
        string? barcode = OrderScenario.Barcode, int? productId = null)
        => new("1", productId, null, barcode, "Item do canal", quantity, price, discount);

    private InboundOrder Recebido(decimal total = 20, string payment = "pix", decimal shipping = 0,
        ChannelOrderState state = ChannelOrderState.Paid, params IncomingItem[] items)
    {
        var inbound = InboundOrder.Receive(7, new IncomingOrder("100", state, null, "{}", PaymentCode: payment, Total: total,
            Shipping: shipping, Items: items.Length == 0 ? [Item()] : items), DateTime.UtcNow);
        typeof(InboundOrder).GetProperty(nameof(InboundOrder.Id))!.SetValue(inbound, 70);
        _inbounds.FindForUpdateAsync(70, Arg.Any<CancellationToken>()).Returns(inbound);
        return inbound;
    }

    private Task<Result> Processar()
        => new InboundProcessor(_inbounds, _channels, _scenario.Base.Companies, _scenario.Base.Users, _scenario.Base.Products,
                _scenario.Base.Blocks, _scenario.Base.Stock, _scenario.Orders, _scenario.Base.Ledger, _scenario.Base.UnitOfWork,
                OrderScenario.Logger<InboundProcessor>())
            .ProcessAsync(70, CancellationToken.None);

    private decimal Saldo() => _scenario.Base.Stock.Stocks.Single(s => s.CompanyId == 1 && s.ProductId == 1).Quantity;

    private static IntegrationErrorCode[] Erros(InboundOrder inbound)
        => inbound.Issues.Where(i => !i.IsWarning).Select(i => i.Code).ToArray();

    [Fact]
    public async Task PedidoPago_ViraVendaSemCaixaEBaixaEstoque()
    {
        Canal();
        var inbound = Recebido(total: 25, shipping: 5);

        Assert.True((await Processar()).IsSuccess);

        var order = Assert.Single(_scenario.Added);
        Assert.Equal((20m, 7, 70, (int?)null), (order.Amount, order.ChannelId, order.InboundOrderId, order.CashSessionId));
        Assert.Equal(OrderPaymentMethod.Pix, Assert.Single(order.OrderPayments).PaymentMethod);
        Assert.Equal(8m, Saldo());
        Assert.Equal(InboundOrderStatus.Completed, inbound.Status);
        Assert.Equal(1, Assert.Single(inbound.Items).ProductId);
    }

    [Fact]
    public async Task GtinDaCaixa_VendeEmUnidadesPeloPrecoDaCaixa()
    {
        Canal();
        OrderScenario.Embalagem(_scenario.Catalog[0], 3, "Caixa com 4", 4, "7890000000048", price: 36m);
        var inbound = Recebido(total: 82, items:
        [
            Item(quantity: 2, price: 36, barcode: "7890000000048"),
            Item(quantity: 1, price: 10)
        ]);

        await Processar();

        Assert.Equal(InboundOrderStatus.Completed, inbound.Status);
        Assert.Empty(inbound.Issues);
        var order = Assert.Single(_scenario.Added);
        Assert.Equal([(8m, 36m, 4), (1m, 10m, 1)],
            order.OrderItems.Select(i => (i.Quantity, i.UnitPrice, i.PackageUnits)));
        Assert.Equal(82m, order.Amount);
        Assert.Equal(1m, Saldo());
    }

    [Fact]
    public async Task IdDoProdutoComSkuDaCaixa_VendeACaixa_EPrecoDiferenteAvisa()
    {
        Canal();
        OrderScenario.Embalagem(_scenario.Catalog[0], 3, "Caixa com 4", 4, "7890000000048");
        var inbound = Recebido(total: 35, items:
        [
            new IncomingItem("1", 1, "7890000000048", null, "Caixa", 1, 35m, 0m)
        ]);

        await Processar();

        Assert.Equal(4m, Assert.Single(Assert.Single(_scenario.Added).OrderItems).Quantity);
        Assert.Equal(IntegrationErrorCode.PriceDifference, Assert.Single(inbound.Issues).Code);
    }

    [Fact]
    public async Task ForaDoMultiplo_FicaComErroProprio()
    {
        Canal();
        _scenario.Catalog[0].SetSaleMultiple(6);
        var inbound = Recebido();

        await Processar();

        Assert.Equal(InboundOrderStatus.Failed, inbound.Status);
        Assert.Equal([IntegrationErrorCode.QuantityNotMultiple], Erros(inbound));
        Assert.Empty(_scenario.Added);
    }

    [Fact]
    public async Task VariosProblemas_SaoTodosApontadosDeUmaVez()
    {
        Canal();
        var inbound = Recebido(total: 999, payment: "boleto", items:
        [
            Item(barcode: "0000000000000"),
            Item(quantity: 50),
            new IncomingItem("2", 2, null, null, null, 0.5m, 20.50m, 99m)
        ]);

        await Processar();

        Assert.Equal(InboundOrderStatus.Failed, inbound.Status);
        var codes = Erros(inbound);
        Assert.Contains(IntegrationErrorCode.PaymentNotMapped, codes);
        Assert.Contains(IntegrationErrorCode.ProductNotFound, codes);
        Assert.Contains(IntegrationErrorCode.InsufficientStock, codes);
        Assert.Contains(IntegrationErrorCode.InvalidValue, codes);
        Assert.Contains(IntegrationErrorCode.TotalMismatch, codes);
        Assert.Empty(_scenario.Added);
        Assert.Empty(_scenario.Base.Stock.Movements);
    }

    [Fact]
    public async Task VendaBloqueada_SeguraOPedido()
    {
        Canal();
        _scenario.Base.Blocks.Bloquear(ProductBlockType.Sale, reason: "recolhimento");
        var inbound = Recebido();

        await Processar();

        var issue = Assert.Single(inbound.Issues);
        Assert.Equal(IntegrationErrorCode.SaleBlocked, issue.Code);
        Assert.Contains("recolhimento", issue.Message);
    }

    [Fact]
    public async Task Ecommerce_PrecoDiferente_MantemOCobradoEAvisa()
    {
        Canal();
        var inbound = Recebido(total: 18, items: Item(price: 9));

        await Processar();

        Assert.Equal(18m, Assert.Single(_scenario.Added).Amount);
        Assert.Equal(IntegrationErrorCode.PriceDifference, Assert.Single(inbound.Issues).Code);
        Assert.False(inbound.NeedsReview);
    }

    [Fact]
    public async Task ForcaDeVendas_PrecoDiferente_EsperaAprovacaoEDepoisVende()
    {
        Canal(ChannelType.SalesForce);
        var inbound = Recebido(total: 19, items: Item(discount: 1));

        await Processar();

        Assert.Equal(InboundOrderStatus.AwaitingApproval, inbound.Status);
        Assert.Empty(_scenario.Added);

        Assert.True(inbound.Approve("Ana", DateTime.UtcNow).IsSuccess);
        await Processar();

        Assert.Equal(19m, Assert.Single(_scenario.Added).Amount);
    }

    [Fact]
    public async Task MesmoProdutoEmLinhasComPrecosDiferentes_MantemOTotal()
    {
        Canal();
        Recebido(total: 30.01m, items: [Item(quantity: 1, price: 10), Item(quantity: 2, price: 10.01m, discount: 0.01m)]);

        await Processar();

        var order = Assert.Single(_scenario.Added);
        Assert.Equal(30.01m, order.Amount);
        Assert.Equal(3m, Assert.Single(order.OrderItems).Quantity);
    }

    [Theory]
    [InlineData(ChannelOrderState.AwaitingPayment, InboundOrderStatus.AwaitingPayment)]
    [InlineData(ChannelOrderState.Canceled, InboundOrderStatus.Canceled)]
    public async Task SemPagamento_NaoGeraVenda(ChannelOrderState state, InboundOrderStatus status)
    {
        Canal();
        var inbound = Recebido(state: state);

        await Processar();

        Assert.Equal(status, inbound.Status);
        Assert.Empty(_scenario.Added);
    }

    [Fact]
    public async Task CanceladoNoCanal_CancelaAVendaUmaVezEDevolveEstoque()
    {
        Canal();
        var inbound = Recebido(state: ChannelOrderState.Canceled);
        var sale = _scenario.VendaDeCanal();
        _inbounds.FindSaleIdAsync(70, Arg.Any<CancellationToken>()).Returns(5);

        await Processar();

        Assert.Equal(OrderStatus.Canceled, sale.Status);
        Assert.Equal(12m, Saldo());
        Assert.Equal(InboundOrderStatus.Canceled, inbound.Status);
        Assert.Empty(_scenario.Added);
    }

    [Fact]
    public async Task PedidoQueMudouDepoisDaVenda_NaoVendeDeNovoEPedeConferencia()
    {
        Canal();
        var inbound = Recebido(total: 30, items: Item(quantity: 3));
        _scenario.VendaDeCanal();
        _inbounds.FindSaleIdAsync(70, Arg.Any<CancellationToken>()).Returns(5);

        await Processar();

        Assert.Empty(_scenario.Added);
        Assert.Empty(_scenario.Base.Stock.Movements);
        Assert.True(inbound.NeedsReview);
        Assert.Equal(IntegrationErrorCode.ChangedAfterSale, Assert.Single(inbound.Issues).Code);
    }

    [Fact]
    public async Task DescartarPedidoQueJaTemVenda_DeveRecusar()
    {
        var inbound = Recebido();
        inbound.Finish(InboundOrderStatus.Failed, InboundAttemptResult.Failed, [], DateTime.UtcNow);
        _inbounds.FindSaleIdAsync(70, Arg.Any<CancellationToken>()).Returns(5);

        var result = await new InboundActionHandler(_inbounds, _scenario.Base.Users, _scenario.Base.UnitOfWork,
                Substitute.For<IInboundSignal>())
            .Handle(new InboundActionCommand(70, InboundAction.Reject, 1, "Desisto"), CancellationToken.None);

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        Assert.Equal(InboundOrderStatus.Failed, inbound.Status);
        await _scenario.Base.NaoDeveSalvar();
    }

    [Fact]
    public async Task ConflitoAoGravar_DevolveFalhaParaTentarDeNovo()
    {
        Canal();
        Recebido();
        _scenario.Base.UnitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Result.Fail("conflito", ErrorType.Conflict));

        Assert.True((await Processar()).IsFailure);
    }
}
