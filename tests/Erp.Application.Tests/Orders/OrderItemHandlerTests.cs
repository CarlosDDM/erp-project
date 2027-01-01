using NSubstitute;
using Erp.Application.Commands.Orders.AddOrderItem;
using Erp.Application.Commands.Orders.RemoveOrderItem;
using Erp.Application.Commands.Orders.UpdateOrderItem;
using Erp.Application.DTOs.Responses;
using Erp.Application.Tests.Users;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.Tests.Orders;

public sealed class OrderItemHandlerTests
{
    private readonly OrderScenario _scenario = new();

    private Task<Result<OrderResponse>> Incluir(int orderId = 5, int productId = 1, decimal quantity = 1m, decimal? expected = null)
        => new AddOrderItemHandler(_scenario.Orders, _scenario.Base.Companies, _scenario.Base.Products,
                _scenario.Base.Blocks, _scenario.Base.UnitOfWork, OrderScenario.Logger<AddOrderItemHandler>())
            .Handle(new AddOrderItemCommand(orderId, new(productId, null, quantity, ExpectedQuantity: expected)),
                CancellationToken.None);

    private Task<Result<OrderResponse>> Alterar(int orderId = 5, int productId = 1, decimal quantity = 3m)
        => new UpdateOrderItemHandler(_scenario.Orders, _scenario.Base.Products, _scenario.Base.Blocks, _scenario.Base.UnitOfWork,
                OrderScenario.Logger<UpdateOrderItemHandler>())
            .Handle(new UpdateOrderItemCommand(orderId, productId, quantity, 0m), CancellationToken.None);

    private Task<Result<OrderResponse>> Retirar(int orderId = 5, int productId = 1)
        => new RemoveOrderItemHandler(_scenario.Orders, _scenario.Base.UnitOfWork,
                OrderScenario.Logger<RemoveOrderItemHandler>())
            .Handle(new RemoveOrderItemCommand(orderId, productId), CancellationToken.None);

    private Task Salvou() => _scenario.Base.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());

    [Fact]
    public async Task Incluir_ProdutoRepetido_DeveSomarSemMexerNoEstoque()
    {
        var order = _scenario.PedidoGravado();

        var result = await Incluir(quantity: 3m);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(5m, Assert.Single(order.OrderItems).Quantity);
        Assert.Equal(50m, order.Amount);
        Assert.Empty(_scenario.Base.Stock.Movements);
        await Salvou();
    }

    [Fact]
    public async Task Incluir_QuantidadeEsperadaDiferente_DeveRecusarSemSomar()
    {
        // Uma inclusão atrasada chega depois que a repetida já entrou.
        var order = _scenario.PedidoGravado();

        var result = await Incluir(quantity: 3m, expected: 0m);

        await _scenario.DeveFalhar(result, ErrorType.Conflict);
        Assert.Equal(2m, Assert.Single(order.OrderItems).Quantity);
        Assert.True((await Incluir(quantity: 3m, expected: 2m)).IsSuccess);
    }

    [Fact]
    public async Task Alterar_DadosValidos_DeveRecalcular()
    {
        var order = _scenario.PedidoGravado();

        var result = await Alterar();

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(30m, order.Amount);
        await Salvou();
    }

    [Fact]
    public async Task Retirar_DadosValidos_DeveRecalcular()
    {
        var order = _scenario.PedidoGravado();

        var result = await Retirar();

        Assert.True(result.IsSuccess, result.Error);
        Assert.Empty(order.OrderItems);
        await Salvou();
    }

    [Fact]
    public async Task Pedido_Inexistente_DeveRetornarNotFound()
    {
        await _scenario.DeveFalhar(await Incluir(9), ErrorType.NotFound);
        await _scenario.DeveFalhar(await Alterar(9), ErrorType.NotFound);
        await _scenario.DeveFalhar(await Retirar(9), ErrorType.NotFound);
    }

    [Fact]
    public async Task Pedido_Aprovado_DeveRetornarConflict()
    {
        _scenario.PedidoGravado(aprovado: true);

        await _scenario.DeveFalhar(await Incluir(), ErrorType.Conflict);
        await _scenario.DeveFalhar(await Alterar(), ErrorType.Conflict);
        await _scenario.DeveFalhar(await Retirar(), ErrorType.Conflict);
    }

    [Fact]
    public async Task Item_ForaDoPedido_DeveRetornarNotFound()
    {
        _scenario.PedidoGravado();

        await _scenario.DeveFalhar(await Alterar(productId: 2), ErrorType.NotFound);
        await _scenario.DeveFalhar(await Retirar(productId: 2), ErrorType.NotFound);
    }

    [Fact]
    public async Task Incluir_ProdutoInexistente_DeveRetornarNotFound()
    {
        _scenario.PedidoGravado();

        await _scenario.DeveFalhar(await Incluir(productId: 9), ErrorType.NotFound);
    }

    [Fact]
    public async Task Alterar_ProdutoExcluido_DeveRetornarNotFound()
    {
        _scenario.PedidoGravado();
        _scenario.Catalog.Clear();

        await _scenario.DeveFalhar(await Alterar(), ErrorType.NotFound);
    }

    [Fact]
    public async Task Incluir_EmpresaDesabilitada_DeveRetornarValidation()
    {
        _scenario.PedidoGravado();
        _scenario.Base.DesabilitarEmpresa(1);

        await _scenario.DeveFalhar(await Incluir(), ErrorType.Validation);
    }

    [Fact]
    public async Task QuantidadeFracionadaEmProdutoUnitario_DeveRetornarValidation()
    {
        _scenario.PedidoGravado();

        await _scenario.DeveFalhar(await Incluir(quantity: 0.5m), ErrorType.Validation);
        await _scenario.DeveFalhar(await Alterar(quantity: 1.5m), ErrorType.Validation);
    }

    [Fact]
    public async Task FalhaAoSalvar_DeveRepassarErro()
    {
        _scenario.PedidoGravado();
        UserTestData.FalharAoSalvar(_scenario.Base.UnitOfWork);

        Assert.Equal(ErrorType.Conflict, (await Incluir()).ErrorType);
        Assert.Equal(ErrorType.Conflict, (await Alterar()).ErrorType);
        Assert.Equal(ErrorType.Conflict, (await Retirar()).ErrorType);
        await _scenario.Orders.DidNotReceive().FindDetailAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }
}
