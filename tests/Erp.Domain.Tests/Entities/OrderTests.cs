using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Domain.Tests.Entities;

public sealed class OrderTests
{
    [Fact]
    public void Create_OrderComDadosValidos_DeveCriarOrderERetornar()
    {
        var start = DateTime.UtcNow;
        var result = Order.Create(1, 2, 50.5m, OrderStatus.Pending);
        var finish = DateTime.UtcNow;

        Assert.True(result.IsSuccess);

        var order = result.Value!;
        Assert.Equal(1, order.CompanyId);
        Assert.Equal(2, order.UserId);
        Assert.Equal(50.5m, order.Amount);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.InRange(order.CreatedAt, start, finish);
        Assert.Null(order.UpdatedAt);
    }

    [Fact]
    public void Create_OrderComAmountZero_DeveCriarOrder()
    {
        var result = Order.Create(1, 2, 0m, OrderStatus.Pending);

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_OrderComCompanyIdInvalido_DeveRetornarError(int companyId)
    {
        var result = Order.Create(companyId, 2, 10m, OrderStatus.Pending);

        Assert.True(result.IsFailure);
        Assert.Equal("O Id da empresa não pode ser zerado ou negativo.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_OrderComUserIdInvalido_DeveRetornarError(int userId)
    {
        var result = Order.Create(1, userId, 10m, OrderStatus.Pending);

        Assert.True(result.IsFailure);
        Assert.Equal("UserId não pode ser negativo.", result.Error);
    }

    [Fact]
    public void Create_OrderComAmountNegativo_DeveRetornarError()
    {
        var result = Order.Create(1, 2, -0.01m, OrderStatus.Pending);

        Assert.True(result.IsFailure);
        Assert.Equal("Amount precisa ser um valor positivo.", result.Error);
    }

    [Fact]
    public void Create_OrderComStatusInvalido_DeveRetornarError()
    {
        var status = (OrderStatus)999;

        var result = Order.Create(1, 2, 10m, status);

        Assert.True(result.IsFailure);
        Assert.Equal($"Esse estado não é valido: {status}", result.Error);
    }
}
