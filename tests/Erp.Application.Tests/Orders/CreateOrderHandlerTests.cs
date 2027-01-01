using NSubstitute;
using Erp.Application.Commands.Orders.CreateOrder;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Tests.Users;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Application.Tests.Orders;

public sealed class CreateOrderHandlerTests
{
    private readonly OrderScenario _scenario = new();

    private Task<Result<OrderResponse>> Executar(int companyId = 1, int userId = 1, params OrderItemRequest[] items)
        => new CreateOrderHandler(_scenario.Orders, _scenario.Base.Companies, _scenario.Base.Products, _scenario.Base.Users,
                _scenario.Base.Blocks, _scenario.Base.UnitOfWork, OrderScenario.Logger<CreateOrderHandler>())
            .Handle(new CreateOrderCommand(companyId, userId, [.. items]), CancellationToken.None);

    [Fact]
    public async Task Handle_SemItens_DeveCriarPedidoVazio()
    {
        var result = await Executar();

        Assert.True(result.IsSuccess, result.Error);
        var order = Assert.Single(_scenario.Added);
        Assert.Equal(0m, order.Amount);
        Assert.Equal(OrderStatus.Pending, order.Status);
        await _scenario.Base.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ComItens_DeveUsarPrecoDoServidorEmUmaUnicaBuscaSemMexerNoEstoque()
    {
        var result = await Executar(items:
            [new(1, null, 1m), new(null, OrderScenario.Barcode, 2m, 1m), new(2, null, 0.5m)]);

        Assert.True(result.IsSuccess, result.Error);
        var order = Assert.Single(_scenario.Added);
        Assert.Equal(39.25m, order.Amount);
        Assert.Equal([3m, 0.5m], order.OrderItems.Select(i => i.Quantity));
        Assert.Empty(_scenario.Base.Stock.Movements);
        await _scenario.Base.Products.Received(1).ListForSaleAsync(Arg.Any<IReadOnlyCollection<int>>(),
            Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<Company>(), Arg.Any<CancellationToken>());
        Assert.Equal(30m, result.Value!.Change);
    }

    [Fact]
    public async Task Handle_FracoesQueSomamInteiroEmProdutoUnitario_DeveAceitar()
    {
        var result = await Executar(items: [new(1, null, 0.5m), new(1, null, 0.5m)]);

        Assert.True(result.IsSuccess, result.Error);
    }

    [Theory]
    [InlineData(9, 1)]
    [InlineData(1, 9)]
    public async Task Handle_EmpresaOuUsuarioInexistente_DeveRetornarNotFound(int companyId, int userId)
        => await _scenario.DeveFalhar(await Executar(companyId, userId), ErrorType.NotFound);

    [Fact]
    public async Task Handle_IdsInvalidos_DeveRetornarValidation()
        => await _scenario.DeveFalhar(await Executar(0), ErrorType.Validation);

    [Fact]
    public async Task Handle_EmpresaDesabilitada_DeveRetornarValidation()
    {
        _scenario.Base.DesabilitarEmpresa(1);

        await _scenario.DeveFalhar(await Executar(), ErrorType.Validation);
    }

    [Fact]
    public async Task Handle_UsuarioDesabilitado_DeveRetornarValidation()
    {
        _scenario.Base.DesabilitarUsuario();

        await _scenario.DeveFalhar(await Executar(), ErrorType.Validation);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(1, OrderScenario.Barcode)]
    public async Task Handle_IdECodigoDeBarrasJuntosOuAusentes_DeveRetornarValidation(int? productId, string? barcode)
        => await _scenario.DeveFalhar(await Executar(items: new OrderItemRequest(productId, barcode, 1m)), ErrorType.Validation);

    [Theory]
    [InlineData(9, null)]
    [InlineData(null, "0000000000")]
    public async Task Handle_ProdutoInexistenteOuExcluido_DeveRetornarNotFound(int? productId, string? barcode)
        => await _scenario.DeveFalhar(await Executar(items: new OrderItemRequest(productId, barcode, 1m)), ErrorType.NotFound);

    [Fact]
    public async Task Handle_ProdutoSemPreco_DeveRetornarValidation()
    {
        _scenario.Catalog.Add(OrderScenario.Produto(3, ProductType.Unit, null));

        var result = await Executar(items: new OrderItemRequest(3, null, 1m));

        Assert.Contains("não possui preço", result.Error);
        await _scenario.DeveFalhar(result, ErrorType.Validation);
    }

    [Fact]
    public async Task Handle_FracaoEmProdutoUnitario_DeveRetornarValidation()
        => await _scenario.DeveFalhar(await Executar(items: new OrderItemRequest(1, null, 1.5m)), ErrorType.Validation);

    [Fact]
    public async Task Handle_DescontoMaiorQueOItem_DeveRetornarValidation()
        => await _scenario.DeveFalhar(await Executar(items: new OrderItemRequest(1, null, 1m, 11m)), ErrorType.Validation);

    [Fact]
    public async Task Handle_FalhaAoSalvar_DeveRepassarErro()
    {
        UserTestData.FalharAoSalvar(_scenario.Base.UnitOfWork);

        var result = await Executar();

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        await _scenario.Orders.DidNotReceive().FindDetailAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }
}
