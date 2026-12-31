using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Domain.Tests.Entities;

public sealed class StockDocumentTests
{
    private static Order Pedido(int id = 0)
    {
        var order = Order.Create(1, 1, 10m, OrderStatus.Approved).Value!;
        typeof(Order).GetProperty(nameof(Order.Id))!.SetValue(order, id);
        return order;
    }

    [Fact]
    public void CreateForOrder_PedidoSemId_DeveGuardarAInstancia()
    {
        var order = Pedido();

        var movement = StockMovement.CreateForOrder(1, 1, 1, StockMovementType.Sale, -1m, order).Value!;

        Assert.Same(order, movement.Order);
        Assert.Null(movement.OrderId);
    }

    [Fact]
    public void CreateForOrder_PedidoGravado_DeveGuardarApenasOId()
    {
        var movement = StockMovement.CreateForOrder(1, 1, 1, StockMovementType.SaleCancellation, 1m, Pedido(7)).Value!;

        Assert.Equal(7, movement.OrderId);
        Assert.Null(movement.Order);
    }

    [Fact]
    public void CreateForOrder_PedidoNulo_DeveRetornarErro()
        => Assert.True(StockMovement.CreateForOrder(1, 1, 1, StockMovementType.Sale, -1m, null!).IsFailure);

    [Fact]
    public void CreateForDevolution_DevolucaoSemId_DeveGuardarAInstancia()
    {
        var devolution = Devolution.Create(1, 1).Value!;

        var movement = StockMovement.CreateForDevolution(1, 1, 1, StockMovementType.Devolution, 1m, devolution).Value!;

        Assert.Same(devolution, movement.Devolution);
        Assert.Null(movement.DevolutionId);
    }

    [Fact]
    public void Create_CancelamentoDeVendaComPedido_DeveCriar()
        => Assert.True(StockMovement.Create(1, 1, 1, StockMovementType.SaleCancellation, 1m, orderId: 1).IsSuccess);

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(1, null)]
    public void Create_CancelamentoDeVendaInvalido_DeveRetornarErro(int quantity, int? orderId)
        => Assert.True(StockMovement.Create(1, 1, 1, StockMovementType.SaleCancellation, quantity, orderId).IsFailure);

    [Theory]
    [InlineData(ProductType.Unit, "2", true)]
    [InlineData(ProductType.Unit, "2.000", true)]
    [InlineData(ProductType.Unit, "-1.5", false)]
    [InlineData(ProductType.Kg, "1.5", true)]
    [InlineData(ProductType.Lt, "0.125", true)]
    public void ValidateQuantity_PorTipoDeProduto_DeveExigirInteiroApenasParaUnidade(ProductType type, string quantity, bool expected)
    {
        var product = Product.Create("Arroz", type).Value!;

        var result = product.ValidateQuantity(decimal.Parse(quantity, System.Globalization.CultureInfo.InvariantCulture));

        Assert.Equal(expected, result.IsSuccess);
    }

    [Fact]
    public void Transfer_TransicaoInvalida_DeveRetornarConflict()
    {
        var transfer = StockTransfer.Create(1, 2, 3).Value!;

        Assert.Equal(ErrorType.Conflict, transfer.Receive().ErrorType);
        Assert.True(transfer.Cancel().IsSuccess);
        Assert.Equal(ErrorType.Conflict, transfer.Send().ErrorType);
        Assert.Equal(ErrorType.Conflict, transfer.Cancel().ErrorType);
        Assert.Equal(ErrorType.Conflict, transfer.AddItem(1, 1m).ErrorType);
    }
}
