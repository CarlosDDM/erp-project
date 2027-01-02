using NSubstitute;
using Erp.Application.Queries.Orders.FindAllOrder;
using Erp.Application.Queries.Orders.FindOrder;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;

namespace Erp.Application.Tests.Orders;

public sealed class FindOrderHandlerTests
{
    private readonly IOrderRepository _repository = Substitute.For<IOrderRepository>();

    [Fact]
    public async Task Handle_PedidoExistente_DeveRetornarItensPagamentosETroco()
    {
        _repository.FindDetailAsync(5, Arg.Any<CancellationToken>()).Returns(OrderScenario.Detalhe());

        var result = await new FindOrderHandler(_repository, OrderScenario.Logger<FindOrderHandler>())
            .Handle(new FindOrderQuery(5), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(30m, result.Value!.Change);
        Assert.Equal(20m, Assert.Single(result.Value.Items).Total);
        Assert.Equal(30m, Assert.Single(result.Value.Payments).Change);
    }

    [Fact]
    public async Task Handle_PedidoInexistente_DeveRetornarNotFound()
    {
        var result = await new FindOrderHandler(_repository, OrderScenario.Logger<FindOrderHandler>())
            .Handle(new FindOrderQuery(9), CancellationToken.None);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task Handle_Listagem_DeveRepassarFiltrosEmUtc()
    {
        var from = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.FromHours(-3));
        _repository.ListAllAsync(2, 10, 1, 3, OrderStatus.Approved, from.UtcDateTime, null, OrderPaymentMethod.Pix,
                Arg.Any<CancellationToken>())
            .Returns(new PagedResult<OrderSummary>([OrderScenario.Detalhe().Order with
            {
                PaymentMethods = [OrderPaymentMethod.Pix], HasDevolution = true
            }], 2, 10, 11));
        _repository.SumApprovedAsync(1, 3, OrderStatus.Approved, from.UtcDateTime, null, OrderPaymentMethod.Pix,
                Arg.Any<CancellationToken>())
            .Returns(123.45m);

        var result = await new FindAllOrderHandler(_repository, OrderScenario.Logger<FindAllOrderHandler>())
            .Handle(new FindAllOrderQuery
            {
                Page = 2, PageSize = 10, CompanyId = 1, UserId = 3, Status = OrderStatus.Approved, From = from,
                PaymentMethod = OrderPaymentMethod.Pix
            }, CancellationToken.None);

        Assert.Equal(11, result.Value!.TotalCount);
        var item = Assert.Single(result.Value.Items);
        Assert.Equal(5, item.Id);
        Assert.Equal([OrderPaymentMethod.Pix], item.PaymentMethods);
        Assert.True(item.HasDevolution);
        Assert.Equal(123.45m, result.Value.PaidAmount);
    }
}
