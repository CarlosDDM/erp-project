using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Domain.Tests.Entities;

public sealed class ChannelOrderTests
{
    [Fact]
    public void CreateForChannel_DeveGuardarCanalEPedidoRecebido()
    {
        var order = Order.CreateForChannel(1, 2, 3, 4).Value!;

        Assert.Equal((3, 4), (order.ChannelId, order.InboundOrderId));
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Null(Order.Create(1, 2).Value!.ChannelId);
    }

    [Theory]
    [InlineData(0, 4)]
    [InlineData(3, 0)]
    public void CreateForChannel_SemCanalOuPedido_DeveFalhar(int channelId, int inboundOrderId)
        => Assert.True(Order.CreateForChannel(1, 2, channelId, inboundOrderId).IsFailure);

    [Fact]
    public void RegisterSale_VendaDeCanal_NaoEntraEmCaixa()
    {
        var order = Order.CreateForChannel(1, 2, 3, 4).Value!;
        order.AddItem(1, 1m, 10m, 0m);
        order.Checkout([new(OrderPaymentMethod.Cash, 10m)]);
        var session = CashSession.Open(1, 2, 0m).Value!;

        var result = session.RegisterSale(order);

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        Assert.Null(order.CashSessionId);
    }
}
