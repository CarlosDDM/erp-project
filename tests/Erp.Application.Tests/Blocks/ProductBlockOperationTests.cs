using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Commands.Devolutions.ApproveDevolution;
using Erp.Application.Commands.Devolutions.CreateDevolution;
using Erp.Application.Commands.Orders.AddOrderItem;
using Erp.Application.Commands.Orders.CancelOrder;
using Erp.Application.Commands.Orders.CheckoutOrder;
using Erp.Application.Commands.Orders.CreateOrder;
using Erp.Application.Commands.Orders.RemoveOrderItem;
using Erp.Application.Commands.Orders.UpdateOrderItem;
using Erp.Application.Commands.Purchases.CreatePurchase;
using Erp.Application.Commands.Stocks.AdjustStock;
using Erp.Application.Commands.StockTransfers.CreateStockTransfer;
using Erp.Application.Commands.StockTransfers.ReceiveStockTransfer;
using Erp.Application.Commands.StockTransfers.SendStockTransfer;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Tests.Orders;
using Erp.Application.Tests.Purchases;
using Erp.Application.Tests.StockTransfers;
using Erp.Application.Tests.Stocks;
using Erp.Application.Tests.Users;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Tests.Blocks;

/// <summary>O que cada bloqueio recusa e o que continua permitido. As empresas são a matriz 1 e a filial 2.</summary>
public sealed class ProductBlockOperationTests
{
    private readonly OrderScenario _scenario = new();

    private StockScenario Base => _scenario.Base;

    private static ILogger<T> Logger<T>() => Substitute.For<ILogger<T>>();

    private void BloquearVenda(int? companyId = null, string? reason = null)
        => Base.Blocks.Bloquear(ProductBlockType.Sale, companyId: companyId, reason: reason);

    private void BloquearEntrada(int? companyId = null, string? reason = null)
        => Base.Blocks.Bloquear(ProductBlockType.StockEntry, companyId: companyId, reason: reason);

    private decimal Saldo(int companyId = 1)
        => Base.Stock.Stocks.SingleOrDefault(s => s.CompanyId == companyId && s.ProductId == 1)?.Quantity ?? 0;

    private static void Bloqueado(Result result, string message)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        Assert.Equal(message, result.Error);
    }

    private Task<Result<OrderResponse>> Criar(int companyId = 1)
        => new CreateOrderHandler(_scenario.Orders, Base.Companies, Base.Products, Base.Users, Base.Blocks,
                Base.UnitOfWork, Logger<CreateOrderHandler>())
            .Handle(new CreateOrderCommand(companyId, 1, [new(1, null, 1m)]), CancellationToken.None);

    private Task<Result<OrderResponse>> Incluir()
        => new AddOrderItemHandler(_scenario.Orders, Base.Companies, Base.Products, Base.Blocks, Base.UnitOfWork,
                Logger<AddOrderItemHandler>())
            .Handle(new AddOrderItemCommand(5, new(1, null, 1m)), CancellationToken.None);

    private Task<Result<OrderResponse>> Alterar(decimal quantity)
        => new UpdateOrderItemHandler(_scenario.Orders, Base.Products, Base.Blocks, Base.UnitOfWork,
                Logger<UpdateOrderItemHandler>())
            .Handle(new UpdateOrderItemCommand(5, 1, quantity, 0m), CancellationToken.None);

    private Task<Result<OrderResponse>> Finalizar()
        => new CheckoutOrderHandler(_scenario.Orders, Base.Companies, Base.Products, Base.Users, _scenario.CashSessions,
                Base.Ledger, Base.Blocks, _scenario.Options, Base.UnitOfWork, Logger<CheckoutOrderHandler>())
            .Handle(new CheckoutOrderCommand(5, [new(OrderPaymentMethod.Cash, 20m)]), CancellationToken.None);

    private Task<Result<StockBalanceResponse>> Ajustar(decimal quantity, int companyId = 1)
        => new AdjustStockHandler(Base.Companies, Base.Products, Base.Users, Base.Ledger, Base.Blocks, Base.UnitOfWork,
                Logger<AdjustStockHandler>())
            .Handle(new AdjustStockCommand(companyId, 1, 1, quantity, "Perda"), CancellationToken.None);

    private Task<Result<StockTransferResponse>> Transferir(int from, int to)
    {
        var repository = StockTransferTestData.Repository();
        repository.FindDetailAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(StockTransferTestData.Detalhe());

        return new CreateStockTransferHandler(repository, Base.Companies, Base.Products, Base.Users, Base.Blocks,
                Base.UnitOfWork, Logger<CreateStockTransferHandler>())
            .Handle(new CreateStockTransferCommand(from, to, 1, [new(1, 3m)]), CancellationToken.None);
    }

    private Task<Result> Enviar(StockTransfer transfer)
        => new SendStockTransferHandler(StockTransferTestData.Repository(transfer), Base.Companies, Base.Users,
                Base.Ledger, Base.Blocks, Base.UnitOfWork, Logger<SendStockTransferHandler>())
            .Handle(new SendStockTransferCommand(10, 1), CancellationToken.None);

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    public async Task Venda_BloqueadaNaLoja_DeveRecusarCriarPedidoComOMotivo(int? companyId)
    {
        BloquearVenda(companyId, "recolhimento do lote.");

        var result = await Criar();

        Bloqueado(result, "A venda de 'Produto 1' está bloqueada nesta loja. Motivo: recolhimento do lote.");
        Assert.Empty(_scenario.Added);
        await Base.NaoDeveSalvar();
    }

    [Fact]
    public async Task Venda_BloqueadaEmOutraLoja_DeveVender()
    {
        BloquearVenda(2);

        var result = await Criar(companyId: 1);

        Assert.True(result.IsSuccess, result.Error);
    }

    [Fact]
    public async Task Venda_BloqueadaNaMatriz_NaoDeveValerNaFilial()
    {
        BloquearVenda(1);

        var result = await Criar(companyId: 2);

        Assert.True(result.IsSuccess, result.Error);
    }

    [Fact]
    public async Task Venda_BloqueadaEmTodas_DeveValerNaFilial()
    {
        BloquearVenda();

        Bloqueado(await Criar(companyId: 2), "A venda de 'Produto 1' está bloqueada nesta loja.");
    }

    [Fact]
    public async Task Venda_SoAEntradaBloqueada_DeveVenderEFinalizar()
    {
        BloquearEntrada();
        _scenario.PedidoGravado();

        var result = await Finalizar();

        Assert.True(result.IsSuccess, result.Error);
    }

    [Fact]
    public async Task Venda_Bloqueada_DeveRecusarIncluirItemEAumentarQuantidade()
    {
        _scenario.PedidoGravado();
        BloquearVenda();

        Bloqueado(await Incluir(), "A venda de 'Produto 1' está bloqueada nesta loja.");

        // Cada requisição relê o pedido gravado; a recusa anterior não ficou nele.
        _scenario.PedidoGravado();
        Bloqueado(await Alterar(3m), "A venda de 'Produto 1' está bloqueada nesta loja.");
        await Base.NaoDeveSalvar();
    }

    [Fact]
    public async Task Venda_Bloqueada_DeveRecusarFinalizarPedidoAberto()
    {
        var order = _scenario.PedidoGravado();
        BloquearVenda(1, "Recolhimento");

        var result = await Finalizar();

        Bloqueado(result, "A venda de 'Produto 1' está bloqueada nesta loja. Motivo: Recolhimento.");
        Assert.Empty(Base.Stock.Movements);
        Assert.Null(order.CashSessionId);
        await Base.NaoDeveSalvar();
    }

    [Fact]
    public async Task Venda_Bloqueada_DevePermitirReduzirQuantidade()
    {
        var order = _scenario.PedidoGravado();
        BloquearVenda();

        var result = await Alterar(1m);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(1m, order.OrderItems.Single().Quantity);
    }

    [Fact]
    public async Task Venda_Bloqueada_DevePermitirRemoverItem()
    {
        var order = _scenario.PedidoGravado();
        BloquearVenda();

        var result = await new RemoveOrderItemHandler(_scenario.Orders, Base.UnitOfWork, Logger<RemoveOrderItemHandler>())
            .Handle(new RemoveOrderItemCommand(5, 1), CancellationToken.None);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Empty(order.OrderItems);
    }

    [Fact]
    public async Task Venda_Bloqueada_DevePermitirCancelarEDevolverAoEstoque()
    {
        var order = _scenario.PedidoGravado(aprovado: true);
        BloquearVenda();
        BloquearEntrada();

        var result = await new CancelOrderHandler(_scenario.Orders, Base.Users, _scenario.CashSessions, Base.Ledger,
                _scenario.Options, Base.UnitOfWork, Logger<CancelOrderHandler>())
            .Handle(new CancelOrderCommand(5, 1, "Desistência"), CancellationToken.None);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(OrderStatus.Canceled, order.Status);
        Assert.Equal(12m, Saldo());
    }

    [Fact]
    public async Task Devolucao_ComVendaEEntradaBloqueadas_DeveRegistrarEDarEntrada()
    {
        var order = _scenario.PedidoGravado(aprovado: true);
        var item = order.OrderItems.Single();
        typeof(OrderItem).GetProperty(nameof(OrderItem.Id))!.SetValue(item, 11);
        BloquearVenda();
        BloquearEntrada();

        var devolutions = Substitute.For<IDevolutionRepository>();
        devolutions.FindProductIdsAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<int, int> { [11] = 1 });
        devolutions.FindDetailAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(new DevolutionDetail(
            new DevolutionSummary(9, 5, 1, "Matriz", 1, "Carlos", null, 0m, DateTime.UtcNow, null), []));
        Base.Products.ListByIdsIncludingDeletedAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(_scenario.Catalog);

        var created = await new CreateDevolutionHandler(devolutions, _scenario.Orders, Base.Companies, Base.Products,
                Base.Users, Base.UnitOfWork, Logger<CreateDevolutionHandler>())
            .Handle(new CreateDevolutionCommand(5, 1, 1, "Defeito", [new DevolutionItemRequest(11, 1m)]),
                CancellationToken.None);

        Assert.True(created.IsSuccess, created.Error);

        devolutions.FindForUpdateAsync(9, Arg.Any<CancellationToken>()).Returns(order.Devolutions.Single());

        var approved = await new ApproveDevolutionHandler(devolutions, Base.Companies, Base.Users, _scenario.CashSessions,
                Base.Ledger, _scenario.Options, Base.UnitOfWork, Logger<ApproveDevolutionHandler>())
            .Handle(new ApproveDevolutionCommand(9, 1, null, OrderPaymentMethod.Pix), CancellationToken.None);

        Assert.True(approved.IsSuccess, approved.Error);
        Assert.Equal(11m, Saldo());
    }

    [Fact]
    public async Task Compra_EntradaBloqueada_DeveRecusar()
    {
        BloquearEntrada(1, "Fornecedor suspenso");
        var suppliers = Substitute.For<ISupplierRepository>();
        suppliers.FirstOrDefaultAsync(1, Arg.Any<CancellationToken>())
            .Returns(Supplier.Create("Fornecedor", "11222333000181", "11999998888", "a@b.com").Value!);
        var purchases = Substitute.For<ISupplierPurchasingRepository>();

        var result = await new CreatePurchaseHandler(purchases, Base.Companies, suppliers, Base.Products, Base.Users,
                Base.Ledger, Base.Blocks, Base.UnitOfWork, Logger<CreatePurchaseHandler>())
            .Handle(new CreatePurchaseCommand(1, 1, 1, [new(1, 3m, 2.50m)]), CancellationToken.None);

        Bloqueado(result, "A entrada de 'Produto 1' no estoque está bloqueada nesta loja. Motivo: Fornecedor suspenso.");
        purchases.DidNotReceive().Add(Arg.Any<SupplierPurchasing>());
        Assert.Empty(Base.Stock.Movements);
        await Base.NaoDeveSalvar();
    }

    [Fact]
    public async Task Ajuste_EntradaBloqueada_DeveRecusarEntradaEAceitarSaida()
    {
        BloquearEntrada();

        Bloqueado(await Ajustar(2m), "A entrada de 'Produto 1' no estoque está bloqueada nesta loja.");
        await Base.NaoDeveSalvar();

        var result = await Ajustar(-2m);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(8m, Saldo());
    }

    [Fact]
    public async Task Ajuste_SoAVendaBloqueada_DeveAceitarEntrada()
    {
        BloquearVenda();

        var result = await Ajustar(2m);

        Assert.True(result.IsSuccess, result.Error);
    }

    [Fact]
    public async Task Transferencia_EntradaBloqueadaNoDestino_DeveRecusarCriar()
    {
        BloquearEntrada(2);

        Bloqueado(await Transferir(1, 2), "A entrada de 'Produto 1' no estoque está bloqueada na loja de destino.");
        await Base.NaoDeveSalvar();
    }

    [Fact]
    public async Task Transferencia_EntradaBloqueadaNaOrigem_DevePermitirTransferirParaFora()
    {
        BloquearEntrada(1);

        var created = await Transferir(1, 2);
        var sent = await Enviar(StockTransferTestData.Transferencia());

        Assert.True(created.IsSuccess, created.Error);
        Assert.True(sent.IsSuccess, sent.Error);
        Assert.Equal(7m, Saldo());
    }

    [Fact]
    public async Task Transferencia_BloqueioDepoisDeCriada_DeveRecusarEnviar()
    {
        BloquearEntrada(2);
        var transfer = StockTransferTestData.Transferencia();

        Bloqueado(await Enviar(transfer), "A entrada de 'Produto 1' no estoque está bloqueada na loja de destino.");
        Assert.Empty(Base.Stock.Movements);
        await Base.NaoDeveSalvar();
    }

    [Fact]
    public async Task Transferencia_JaEnviada_DevePermitirReceber()
    {
        BloquearEntrada();

        var result = await new ReceiveStockTransferHandler(
                StockTransferTestData.Repository(StockTransferTestData.Transferencia(StockTransferStatus.Sent)),
                Base.Users, Base.Ledger, Base.UnitOfWork, Logger<ReceiveStockTransferHandler>())
            .Handle(new ReceiveStockTransferCommand(10, 1), CancellationToken.None);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(3m, Saldo(2));
    }
}
