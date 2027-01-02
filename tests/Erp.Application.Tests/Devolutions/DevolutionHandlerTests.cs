using NSubstitute;
using Erp.Application.Commands.Devolutions.ApproveDevolution;
using Erp.Application.Commands.Devolutions.CancelDevolution;
using Erp.Application.Commands.Devolutions.CreateDevolution;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Devolutions.FindAllDevolution;
using Erp.Application.Queries.Devolutions.FindDevolution;
using Erp.Application.Tests.Orders;
using Erp.Application.Tests.Users;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;

namespace Erp.Application.Tests.Devolutions;

public sealed class DevolutionHandlerTests
{
    private readonly OrderScenario _scenario = new();
    private readonly IDevolutionRepository _devolutions = Substitute.For<IDevolutionRepository>();

    public DevolutionHandlerTests()
    {
        _devolutions.FindDetailAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(Detalhe());
        _devolutions.FindProductIdsAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<int, int> { [11] = 1 });
        _scenario.Base.Products
            .ListByIdsIncludingDeletedAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(call => _scenario.Catalog
                .Where(p => call.ArgAt<IReadOnlyCollection<int>>(0).Contains(p.Id))
                .ToList());
    }

    private static DevolutionDetail Detalhe() => new(
        new DevolutionSummary(9, 5, 1, "Matriz", 1, "Carlos", null, 0m, DateTime.UtcNow, null),
        [new DevolutionItemDetail(101, 11, 1, "Produto 1", null, 1m, true, 10m, DevolutionItemStatus.Pending,
            DateTime.UtcNow)]);

    private static void Definir(object entity, string property, int value)
        => entity.GetType().GetProperty(property)!.SetValue(entity, value);

    /// <summary>Pedido aprovado 5 com a linha 11: 2 unidades do produto 1.</summary>
    private Order PedidoAprovado()
    {
        var order = _scenario.PedidoGravado(aprovado: true);
        Definir(order.OrderItems.Single(), nameof(OrderItem.Id), 11);
        return order;
    }

    /// <summary>Devolução 9, item 101, de 1 unidade.</summary>
    private Devolution DevolucaoGravada(bool voltaAoEstoque = true)
    {
        var devolution = PedidoAprovado().AddDevolution(1, 1, "Defeito", [new(11, 1m, voltaAoEstoque)]).Value!;
        Definir(devolution, nameof(Devolution.Id), 9);
        Definir(devolution.DevolutionItems.Single(), nameof(DevolutionItem.Id), 101);
        _devolutions.FindForUpdateAsync(9, Arg.Any<CancellationToken>()).Returns(devolution);
        return devolution;
    }

    private Task<Result<DevolutionResponse>> Registrar(int orderId = 5, int companyId = 1, int userId = 1,
        decimal quantity = 1m, int orderItemId = 11)
        => new CreateDevolutionHandler(_devolutions, _scenario.Orders, _scenario.Base.Companies, _scenario.Base.Products,
                _scenario.Base.Users, _scenario.Base.UnitOfWork, OrderScenario.Logger<CreateDevolutionHandler>())
            .Handle(new CreateDevolutionCommand(orderId, companyId, userId, "Defeito",
                [new DevolutionItemRequest(orderItemId, quantity)]), CancellationToken.None);

    private Task<Result<DevolutionResponse>> Aprovar(int id = 9, int userId = 1, List<int>? itemIds = null,
        OrderPaymentMethod? refundMethod = OrderPaymentMethod.Pix)
        => new ApproveDevolutionHandler(_devolutions, _scenario.Base.Companies, _scenario.Base.Users,
                _scenario.CashSessions, _scenario.Base.Ledger, _scenario.Options, _scenario.Base.UnitOfWork, OrderScenario.Logger<ApproveDevolutionHandler>())
            .Handle(new ApproveDevolutionCommand(id, userId, itemIds, refundMethod), CancellationToken.None);

    private Task<Result<DevolutionResponse>> Cancelar(int id = 9, List<int>? itemIds = null)
        => new CancelDevolutionHandler(_devolutions, _scenario.Base.UnitOfWork,
                OrderScenario.Logger<CancelDevolutionHandler>())
            .Handle(new CancelDevolutionCommand(id, itemIds), CancellationToken.None);

    private decimal Saldo() => _scenario.Base.Stock.Stocks.Single(s => s.CompanyId == 1 && s.ProductId == 1).Quantity;

    private Task Salvou() => _scenario.Base.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());

    private async Task DeveFalhar(Result<DevolutionResponse> result, ErrorType type)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(type, result.ErrorType);
        Assert.Empty(_scenario.Base.Stock.Movements);
        Assert.Empty(_scenario.Caixa.Movements);
        await _scenario.Base.NaoDeveSalvar();
    }

    [Fact]
    public async Task Registrar_DadosValidos_DeveSalvarSemMovimentarEstoque()
    {
        var order = PedidoAprovado();

        var result = await Registrar();

        Assert.True(result.IsSuccess, result.Error);
        var item = Assert.Single(Assert.Single(order.Devolutions).DevolutionItems);
        Assert.Equal(10m, item.RefundAmount);
        Assert.Empty(_scenario.Base.Stock.Movements);
        await Salvou();
    }

    [Fact]
    public async Task Registrar_PedidoItemEmpresaOuUsuarioInexistente_DeveRetornarNotFound()
    {
        await DeveFalhar(await Registrar(orderId: 9), ErrorType.NotFound);

        PedidoAprovado();

        await DeveFalhar(await Registrar(orderItemId: 99), ErrorType.NotFound);
        await DeveFalhar(await Registrar(companyId: 99), ErrorType.NotFound);
        await DeveFalhar(await Registrar(userId: 99), ErrorType.NotFound);
    }

    [Fact]
    public async Task Registrar_PedidoPendenteOuQuantidadeExcedente_DeveRetornarConflict()
    {
        _scenario.PedidoGravado();

        await DeveFalhar(await Registrar(), ErrorType.Conflict);

        PedidoAprovado();

        await DeveFalhar(await Registrar(quantity: 3m), ErrorType.Conflict);
    }

    [Fact]
    public async Task Registrar_FracaoEmProdutoPorUnidade_DeveRetornarValidation()
    {
        PedidoAprovado();

        await DeveFalhar(await Registrar(quantity: 0.5m), ErrorType.Validation);
    }

    [Fact]
    public async Task Registrar_EmpresaOuUsuarioDesabilitado_DeveRetornarValidation()
    {
        PedidoAprovado();
        _scenario.Base.DesabilitarUsuario();

        await DeveFalhar(await Registrar(), ErrorType.Validation);

        PedidoAprovado();
        _scenario.Base.DesabilitarEmpresa(1);

        await DeveFalhar(await Registrar(), ErrorType.Validation);
    }

    [Fact]
    public async Task Registrar_FalhaAoSalvar_DeveRepassarErro()
    {
        PedidoAprovado();
        UserTestData.FalharAoSalvar(_scenario.Base.UnitOfWork);

        Assert.Equal(ErrorType.Conflict, (await Registrar()).ErrorType);
        await _devolutions.DidNotReceive().FindDetailAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Aprovar_VendaDeCanalSemForma_DeveReembolsarNoCanalSemCaixa()
    {
        var devolution = DevolucaoGravada();
        _devolutions.IsChannelSaleAsync(5, Arg.Any<CancellationToken>()).Returns(true);
        _scenario.SemCaixa(1);

        var result = await Aprovar(refundMethod: null);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(DevolutionItemStatus.Approved, devolution.DevolutionItems.Single().Status);
        Assert.Equal(11m, Saldo());
        Assert.Empty(_scenario.Caixa.Movements);
    }

    [Fact]
    public async Task Aprovar_VendaDeCanalComForma_DeveSairDoCaixaInformado()
    {
        DevolucaoGravada();
        _devolutions.IsChannelSaleAsync(5, Arg.Any<CancellationToken>()).Returns(true);

        var result = await Aprovar();

        Assert.True(result.IsSuccess, result.Error);
        Assert.Single(_scenario.Caixa.Movements);
    }

    [Fact]
    public async Task Aprovar_VendaDoPdvSemForma_DeveContinuarExigindo()
    {
        DevolucaoGravada();

        await DeveFalhar(await Aprovar(refundMethod: null), ErrorType.Validation);
    }

    [Fact]
    public async Task Aprovar_ItemQueVoltaAoEstoque_DeveDarEntradaLigadaADevolucao()
    {
        var devolution = DevolucaoGravada();
        _scenario.Base.Users.FirstOrDefaultAsync(2, Arg.Any<CancellationToken>()).Returns(UserTestData.Usuario(2));

        var result = await Aprovar(userId: 2);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(DevolutionItemStatus.Approved, devolution.DevolutionItems.Single().Status);
        Assert.Equal(11m, Saldo());
        var movement = Assert.Single(_scenario.Base.Stock.Movements);
        Assert.Equal(StockMovementType.Devolution, movement.Type);
        Assert.Equal(1m, movement.Quantity);
        Assert.Equal(9, movement.DevolutionId);
        Assert.Equal(2, movement.UserId);
        Assert.Equal(1, movement.CompanyId);
        await Salvou();
    }

    [Fact]
    public async Task Aprovar_ComReembolso_DeveLancarNoCaixaDeQuemAprova()
    {
        DevolucaoGravada();

        var result = await Aprovar(refundMethod: OrderPaymentMethod.Cash);

        Assert.True(result.IsSuccess, result.Error);
        var movement = Assert.Single(_scenario.Caixa.Movements);
        Assert.Equal(CashMovementType.DevolutionRefund, movement.Type);
        Assert.Equal(OrderPaymentMethod.Cash, movement.PaymentMethod);
        Assert.Equal(10m, movement.Amount);
        Assert.Equal(9, movement.DevolutionId);
        Assert.Equal(5, movement.OrderId);
        await Salvou();
    }

    [Fact]
    public async Task Aprovar_ReembolsoSemForma_DeveRetornarValidation()
    {
        DevolucaoGravada();

        await DeveFalhar(await Aprovar(refundMethod: null), ErrorType.Validation);
    }

    [Fact]
    public async Task Aprovar_ReembolsoSemCaixaNaLojaQueRecebe_DeveRetornarConflict()
    {
        DevolucaoGravada();
        _scenario.CaixaAberto(6, userId: 1, companyId: 2);

        await DeveFalhar(await Aprovar(), ErrorType.Conflict);

        DevolucaoGravada();
        _scenario.SemCaixa(1);

        await DeveFalhar(await Aprovar(), ErrorType.Conflict);
    }

    [Fact]
    public async Task Aprovar_ReembolsoEmDinheiroMaiorQueOCaixa_DeveRetornarConflict()
    {
        DevolucaoGravada();
        var caixa = _scenario.CaixaAberto(6, userId: 1, openingAmount: 9.99m);

        await DeveFalhar(await Aprovar(refundMethod: OrderPaymentMethod.Cash), ErrorType.Conflict);

        Assert.Empty(caixa.Movements);
    }

    [Fact]
    public async Task Aprovar_ReembolsoZero_NaoExigeFormaNemCaixa()
    {
        var order = _scenario.PedidoGravado();
        order.UpdateItem(1, 2m, 19.99m);
        order.Checkout([new(OrderPaymentMethod.Pix, 0.01m)]);
        Definir(order.OrderItems.Single(), nameof(OrderItem.Id), 11);
        var devolution = order.AddDevolution(1, 1, null, [new(11, 0.5m)]).Value!;
        Definir(devolution, nameof(Devolution.Id), 9);
        _devolutions.FindForUpdateAsync(9, Arg.Any<CancellationToken>()).Returns(devolution);
        Assert.Equal(0m, devolution.DevolutionItems.Single().RefundAmount);
        _scenario.SemCaixa(1);

        var result = await Aprovar(refundMethod: null);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Empty(_scenario.Caixa.Movements);
        await Salvou();
    }

    [Fact]
    public async Task Aprovar_ItemAvariado_NaoDeveMovimentarEstoque()
    {
        DevolucaoGravada(voltaAoEstoque: false);

        var result = await Aprovar();

        Assert.True(result.IsSuccess, result.Error);
        Assert.Empty(_scenario.Base.Stock.Movements);
        await Salvou();
    }

    [Fact]
    public async Task Aprovar_DevolucaoItemOuUsuarioInexistente_DeveRetornarNotFound()
    {
        await DeveFalhar(await Aprovar(8), ErrorType.NotFound);

        DevolucaoGravada();

        await DeveFalhar(await Aprovar(itemIds: [999]), ErrorType.NotFound);
        await DeveFalhar(await Aprovar(userId: 99), ErrorType.NotFound);
    }

    [Fact]
    public async Task Aprovar_ItemJaCancelado_DeveRetornarConflict()
    {
        DevolucaoGravada().Cancel();

        await DeveFalhar(await Aprovar(itemIds: [101]), ErrorType.Conflict);
    }

    [Fact]
    public async Task Aprovar_EmpresaDesabilitada_DeveRetornarValidation()
    {
        DevolucaoGravada();
        _scenario.Base.DesabilitarEmpresa(1);

        await DeveFalhar(await Aprovar(), ErrorType.Validation);
    }

    [Fact]
    public async Task Aprovar_FalhaAoSalvar_DeveRepassarErro()
    {
        DevolucaoGravada();
        UserTestData.FalharAoSalvar(_scenario.Base.UnitOfWork);

        Assert.Equal(ErrorType.Conflict, (await Aprovar()).ErrorType);
    }

    [Fact]
    public async Task Cancelar_ItemPendente_DeveCancelarSemMovimentarEstoque()
    {
        var devolution = DevolucaoGravada();

        var result = await Cancelar();

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(DevolutionItemStatus.Canceled, devolution.DevolutionItems.Single().Status);
        Assert.Empty(_scenario.Base.Stock.Movements);
        await Salvou();
    }

    [Fact]
    public async Task Cancelar_InexistenteOuNaoPendente_DeveFalharSemSalvar()
    {
        await DeveFalhar(await Cancelar(8), ErrorType.NotFound);

        DevolucaoGravada().Approve();

        await DeveFalhar(await Cancelar(itemIds: [101]), ErrorType.Conflict);
    }

    [Fact]
    public async Task Cancelar_FalhaAoSalvar_DeveRepassarErro()
    {
        DevolucaoGravada();
        UserTestData.FalharAoSalvar(_scenario.Base.UnitOfWork);

        Assert.Equal(ErrorType.Conflict, (await Cancelar()).ErrorType);
    }

    [Fact]
    public async Task Buscar_ExistenteEInexistente_DeveRetornarDadosOuNotFound()
    {
        var handler = new FindDevolutionHandler(_devolutions, OrderScenario.Logger<FindDevolutionHandler>());

        var found = await handler.Handle(new FindDevolutionQuery(9), CancellationToken.None);
        Assert.Equal("Produto 1", Assert.Single(found.Value!.Items).ProductName);

        _devolutions.FindDetailAsync(8, Arg.Any<CancellationToken>()).Returns((DevolutionDetail?)null);
        var missing = await handler.Handle(new FindDevolutionQuery(8), CancellationToken.None);
        Assert.Equal(ErrorType.NotFound, missing.ErrorType);
    }

    [Fact]
    public async Task Listar_ComFiltros_DeveConverterDatasParaUtc()
    {
        var from = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.FromHours(-3));
        _devolutions.ListAllAsync(2, 10, 5, 1, from.UtcDateTime, null, true, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<DevolutionSummary>([Detalhe().Devolution with { HasPendingItems = true }], 2, 10, 11));

        var result = await new FindAllDevolutionHandler(_devolutions, OrderScenario.Logger<FindAllDevolutionHandler>())
            .Handle(new FindAllDevolutionQuery { Page = 2, PageSize = 10, OrderId = 5, CompanyId = 1, From = from, OnlyPending = true },
                CancellationToken.None);

        var item = Assert.Single(result.Value!.Items);
        Assert.Equal(9, item.Id);
        Assert.True(item.HasPendingItems);
    }
}
