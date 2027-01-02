using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Inputs;

namespace Erp.Domain.Tests.Entities;

public sealed class InboundOrderTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static IncomingOrder Entrega(ChannelOrderState state = ChannelOrderState.Paid, int minute = 0,
        decimal quantity = 1m, string? payload = null)
        => new("100", state, Now.AddMinutes(minute), payload ?? $"{state} {minute} {quantity}", Total: quantity * 10,
            Items: [new IncomingItem("1", null, "789", null, "Café", quantity, 10m, 0m)]);

    private static InboundOrder Recebido(IncomingOrder? incoming = null)
        => InboundOrder.Receive(1, incoming ?? Entrega(), Now);

    private static void Processado(InboundOrder order, InboundOrderStatus status = InboundOrderStatus.Completed)
        => order.Finish(status, InboundAttemptResult.Sold, [], Now);

    [Fact]
    public void Receive_DeveEntrarNaFilaComOsItens()
    {
        var order = Recebido();

        Assert.Equal(InboundOrderStatus.Received, order.Status);
        Assert.Equal(1, Assert.Single(order.Items).Line);
    }

    [Fact]
    public void Apply_EntregaRepetida_NaoMudaNada()
    {
        var order = Recebido();
        Processado(order);

        Assert.False(order.Apply(Entrega(), Now.AddMinutes(1)));
        Assert.Equal(InboundOrderStatus.Completed, order.Status);
    }

    [Fact]
    public void Apply_MesmoConteudoComOutroCorpo_NaoVoltaParaAFila()
    {
        var order = Recebido();
        Processado(order, InboundOrderStatus.Failed);

        Assert.True(order.Apply(Entrega(minute: 1), Now));
        Assert.Equal(InboundOrderStatus.Failed, order.Status);
    }

    [Fact]
    public void Apply_ConteudoNovo_VoltaParaAFilaEPerdeAAprovacao()
    {
        var order = Recebido();
        order.Finish(InboundOrderStatus.AwaitingApproval, InboundAttemptResult.Waiting, [], Now);
        Assert.True(order.Approve("Ana", Now).IsSuccess);

        order.Apply(Entrega(minute: 1, quantity: 2), Now);

        Assert.Equal(InboundOrderStatus.Received, order.Status);
        Assert.False(order.PriceApproved);
        Assert.Equal(2m, Assert.Single(order.Items).Quantity);
    }

    [Theory]
    [InlineData(ChannelOrderState.Paid, -1)]
    [InlineData(ChannelOrderState.Paid, 0)]
    public void Apply_EntregaAtrasada_NaoDesfazOCancelamento(ChannelOrderState state, int minute)
    {
        var order = Recebido(Entrega(ChannelOrderState.Canceled));
        Processado(order, InboundOrderStatus.Canceled);

        order.Apply(Entrega(state, minute, payload: "atrasada"), Now);

        Assert.Equal(ChannelOrderState.Canceled, order.State);
        Assert.Equal(InboundOrderStatus.Canceled, order.Status);
        Assert.Equal(InboundAttemptResult.Ignored, order.Attempts.Last().Result);
    }

    [Fact]
    public void Apply_Exclusao_MantemOConteudoENaoDeixaReviverComAvisoAntigo()
    {
        var order = Recebido();

        order.Apply(new IncomingOrder("100", ChannelOrderState.Canceled, null, "{}") { OnlyState = true }, Now.AddHours(1));
        order.Apply(Entrega(minute: 30, payload: "antiga"), Now.AddHours(2));

        Assert.Equal(ChannelOrderState.Canceled, order.State);
        Assert.Single(order.Items);
    }

    [Fact]
    public void Apply_Restaurado_ValeMesmoComDataAntiga()
    {
        var order = Recebido();
        order.Apply(new IncomingOrder("100", ChannelOrderState.Canceled, null, "{}") { OnlyState = true }, Now.AddHours(1));

        order.Apply(Entrega(minute: 30, payload: "restaurado") with { Restored = true }, Now.AddHours(2));

        Assert.Equal(ChannelOrderState.Paid, order.State);
    }

    [Fact]
    public void Apply_Recusado_SoOCancelamentoReabre()
    {
        var order = Recebido();
        order.Finish(InboundOrderStatus.Failed, InboundAttemptResult.Failed, [], Now);
        Assert.True(order.Reject("Ana", "Sem o produto", Now).IsSuccess);

        order.Apply(Entrega(minute: 1, quantity: 3), Now);
        Assert.Equal(InboundOrderStatus.Rejected, order.Status);

        order.Apply(Entrega(ChannelOrderState.Canceled, minute: 2), Now);
        Assert.Equal(InboundOrderStatus.Received, order.Status);
    }

    [Fact]
    public void ScheduleRetry_EsperaCadaVezMaisEDesisteNoLimite()
    {
        var order = Recebido();
        var delays = new List<double>();

        for (var i = 1; i < InboundOrder.MaxAttempts; i++)
        {
            order.ScheduleRetry("conflito", Now);
            Assert.Equal(InboundOrderStatus.Received, order.Status);
            delays.Add((order.NextAttemptAt!.Value - Now).TotalSeconds);
        }

        Assert.Equal(delays.Order(), delays);
        Assert.True(delays[^1] > delays[0]);

        order.ScheduleRetry("conflito", Now);

        Assert.Equal(InboundOrderStatus.Failed, order.Status);
        Assert.Equal(IntegrationErrorCode.TemporaryFailure, Assert.Single(order.Issues).Code);
        Assert.True(order.Reprocess(Now).IsSuccess);
        Assert.Equal(0, order.AttemptCount);
    }

    [Fact]
    public void Acoes_NaSituacaoErrada_DevemFalhar()
    {
        var order = Recebido();
        Processado(order);

        Assert.True(order.Approve("Ana", Now).IsFailure);
        Assert.True(order.Reject("Ana", "x", Now).IsFailure);
        Assert.True(order.Reprocess(Now).IsFailure);
        Assert.True(order.Review("Ana", Now).IsFailure);
    }

    [Fact]
    public void SalesChannel_PagamentosIgnoramMaiusculasERecusamRepetido()
    {
        var channel = SalesChannel.Create("Loja virtual", ChannelType.Ecommerce, 1, 1, new string('a', 32)).Value!;

        Assert.True(channel.SetPayments([new("PIX", OrderPaymentMethod.Pix)]).IsSuccess);
        Assert.Equal(OrderPaymentMethod.Pix, channel.PaymentMethodFor("pix"));
        Assert.Null(channel.PaymentMethodFor("bacs"));
        Assert.True(channel.SetPayments([new("a", OrderPaymentMethod.Pix), new(" A ", OrderPaymentMethod.Cash)]).IsFailure);
    }
}
