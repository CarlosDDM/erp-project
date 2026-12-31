using NSubstitute;
using Erp.Application.Commands.Orders.CancelOrder;
using Erp.Application.Commands.Orders.CheckoutOrder;
using Erp.Application.DTOs.Responses;
using Erp.Application.Tests.Users;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.Tests.Orders;

public sealed class CheckoutOrderHandlerTests
{
    private readonly OrderScenario _scenario = new();

    private Task<Result<OrderResponse>> Finalizar(int orderId = 5, decimal amount = 20m)
        => new CheckoutOrderHandler(_scenario.Orders, _scenario.Base.Companies, _scenario.Base.Products,
                _scenario.Base.Users, _scenario.Base.Ledger, _scenario.Base.UnitOfWork,
                OrderScenario.Logger<CheckoutOrderHandler>())
            .Handle(new CheckoutOrderCommand(orderId, [new(OrderPaymentMethod.Cash, amount)]), CancellationToken.None);

    private Task<Result<OrderResponse>> Cancelar(int orderId = 5, int userId = 1, string reason = "Desistência")
        => new CancelOrderHandler(_scenario.Orders, _scenario.Base.Users, _scenario.Base.Ledger, _scenario.Base.UnitOfWork,
                OrderScenario.Logger<CancelOrderHandler>())
            .Handle(new CancelOrderCommand(orderId, userId, reason), CancellationToken.None);

    private decimal Saldo() => _scenario.Base.Stock.Stocks.Single(s => s.CompanyId == 1 && s.ProductId == 1).Quantity;

    private Task Salvou() => _scenario.Base.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());

    [Fact]
    public async Task Finalizar_DadosValidos_DeveAprovarEBaixarEstoque()
    {
        var order = _scenario.PedidoGravado();

        var result = await Finalizar(amount: 50m);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(OrderStatus.Approved, order.Status);
        Assert.Equal(8m, Saldo());
        var movement = Assert.Single(_scenario.Base.Stock.Movements);
        Assert.Equal(StockMovementType.Sale, movement.Type);
        Assert.Equal(-2m, movement.Quantity);
        Assert.Equal(5, movement.OrderId);
        Assert.Equal(1, movement.UserId);
        await Salvou();
    }

    [Fact]
    public async Task Finalizar_EstoqueInsuficiente_DeveRetornarConflictSemSalvar()
    {
        var order = _scenario.PedidoGravado();
        order.UpdateItem(1, 11m, 0m);

        var result = await Finalizar(amount: 110m);

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        Assert.Contains("Estoque insuficiente", result.Error);
        await _scenario.Base.NaoDeveSalvar();
    }

    [Fact]
    public async Task Finalizar_PedidoInexistente_DeveRetornarNotFound()
        => await _scenario.DeveFalhar(await Finalizar(9), ErrorType.NotFound);

    [Fact]
    public async Task Finalizar_PedidoAprovado_DeveRetornarConflict()
    {
        _scenario.PedidoGravado(aprovado: true);

        await _scenario.DeveFalhar(await Finalizar(), ErrorType.Conflict);
    }

    [Fact]
    public async Task Finalizar_PagamentoInsuficiente_DeveRetornarValidation()
    {
        _scenario.PedidoGravado();

        await _scenario.DeveFalhar(await Finalizar(amount: 19m), ErrorType.Validation);
    }

    [Fact]
    public async Task Finalizar_EmpresaOuUsuarioDesabilitado_DeveRetornarValidation()
    {
        _scenario.PedidoGravado();
        _scenario.Base.DesabilitarUsuario();

        await _scenario.DeveFalhar(await Finalizar(), ErrorType.Validation);

        _scenario.PedidoGravado();
        _scenario.Base.DesabilitarEmpresa(1);

        await _scenario.DeveFalhar(await Finalizar(), ErrorType.Validation);
    }

    [Fact]
    public async Task Finalizar_ProdutoExcluido_DeveRetornarNotFound()
    {
        _scenario.PedidoGravado();
        _scenario.Catalog.Clear();

        await _scenario.DeveFalhar(await Finalizar(), ErrorType.NotFound);
    }

    [Fact]
    public async Task Finalizar_FalhaAoSalvar_DeveRepassarErro()
    {
        _scenario.PedidoGravado();
        UserTestData.FalharAoSalvar(_scenario.Base.UnitOfWork);

        Assert.Equal(ErrorType.Conflict, (await Finalizar()).ErrorType);
        await _scenario.Orders.DidNotReceive().FindDetailAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Cancelar_PedidoAprovado_DeveDevolverEstoqueComOUsuarioQueCancelou()
    {
        var order = _scenario.PedidoGravado(aprovado: true);
        _scenario.Base.Users.FirstOrDefaultAsync(2, Arg.Any<CancellationToken>()).Returns(UserTestData.Usuario(2));

        var result = await Cancelar(userId: 2);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(OrderStatus.Canceled, order.Status);
        Assert.Equal(12m, Saldo());
        var movement = Assert.Single(_scenario.Base.Stock.Movements);
        Assert.Equal(StockMovementType.SaleCancellation, movement.Type);
        Assert.Equal(2m, movement.Quantity);
        Assert.Equal(2, movement.UserId);
        Assert.Equal(5, movement.OrderId);
        await Salvou();
    }

    [Fact]
    public async Task Cancelar_PedidoPendente_NaoDeveMovimentarEstoque()
    {
        var order = _scenario.PedidoGravado();

        var result = await Cancelar();

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(OrderStatus.Canceled, order.Status);
        Assert.Empty(_scenario.Base.Stock.Movements);
        await Salvou();
    }

    [Fact]
    public async Task Cancelar_PedidoOuUsuarioInexistente_DeveRetornarNotFound()
    {
        await _scenario.DeveFalhar(await Cancelar(9), ErrorType.NotFound);

        _scenario.PedidoGravado(aprovado: true);

        await _scenario.DeveFalhar(await Cancelar(userId: 9), ErrorType.NotFound);
    }

    [Fact]
    public async Task Cancelar_PedidoJaCancelado_DeveRetornarConflict()
    {
        _scenario.PedidoGravado().Cancel("Erro");

        await _scenario.DeveFalhar(await Cancelar(), ErrorType.Conflict);
    }

    [Fact]
    public async Task Cancelar_SemMotivo_DeveRetornarValidation()
    {
        _scenario.PedidoGravado();

        await _scenario.DeveFalhar(await Cancelar(reason: " "), ErrorType.Validation);
    }

    [Fact]
    public async Task Cancelar_FalhaAoSalvar_DeveRepassarErro()
    {
        _scenario.PedidoGravado(aprovado: true);
        UserTestData.FalharAoSalvar(_scenario.Base.UnitOfWork);

        Assert.Equal(ErrorType.Conflict, (await Cancelar()).ErrorType);
    }
}
