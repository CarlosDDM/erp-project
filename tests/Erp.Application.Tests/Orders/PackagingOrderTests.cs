using NSubstitute;
using Erp.Application.Commands.Orders.AddOrderItem;
using Erp.Application.Commands.Orders.CheckoutOrder;
using Erp.Application.Commands.Orders.CreateOrder;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.ValueObjects;

namespace Erp.Application.Tests.Orders;

public sealed class PackagingOrderTests
{
    private readonly OrderScenario _scenario = new();

    private ProductPackaging Caixa(decimal? price = null)
    {
        var packaging = OrderScenario.Embalagem(_scenario.Catalog[0], 3, "Caixa com 6", 6, "7890000000062", price);
        return packaging;
    }

    private Task<Result<OrderResponse>> Criar(params OrderItemRequest[] items)
        => new CreateOrderHandler(_scenario.Orders, _scenario.Base.Companies, _scenario.Base.Products, _scenario.Base.Users,
                _scenario.Base.Blocks, _scenario.Base.UnitOfWork, OrderScenario.Logger<CreateOrderHandler>())
            .Handle(new CreateOrderCommand(1, 1, [.. items]), CancellationToken.None);

    private Task<Result<OrderResponse>> Receber(decimal amount)
        => new CheckoutOrderHandler(_scenario.Orders, _scenario.Base.Companies, _scenario.Base.Products, _scenario.Base.Users,
                _scenario.CashSessions, _scenario.Base.Ledger, _scenario.Base.Blocks, _scenario.Options,
                _scenario.Base.UnitOfWork, OrderScenario.Logger<CheckoutOrderHandler>())
            .Handle(new CheckoutOrderCommand(5, [new(OrderPaymentMethod.Pix, amount)]), CancellationToken.None);

    [Fact]
    public async Task Criar_PeloCodigoDaCaixa_VendeAsUnidadesComOPrecoDela()
    {
        Caixa(price: 50m);

        var result = await Criar(new OrderItemRequest(null, "7890000000062", 2m),
            new OrderItemRequest(null, OrderScenario.Barcode, 1m));

        Assert.True(result.IsSuccess, result.Error);
        var order = Assert.Single(_scenario.Added);
        Assert.Equal([(12m, 50m, (int?)3, 6), (1m, 10m, null, 1)],
            order.OrderItems.Select(i => (i.Quantity, i.UnitPrice, i.PackagingId, i.PackageUnits)));
        Assert.Equal(110m, order.Amount);
    }

    [Fact]
    public async Task Criar_CaixaSemPrecoProprio_CobraAsUnidades()
    {
        Caixa();

        await Criar(new OrderItemRequest(1, null, 1m, PackagingId: 3));

        Assert.Equal(60m, Assert.Single(_scenario.Added).Amount);
    }

    [Fact]
    public async Task Criar_EmbalagemDesativadaOuDeOutroProduto_DeveRecusar()
    {
        Caixa().SetActive(false);

        await _scenario.DeveFalhar(await Criar(new OrderItemRequest(1, null, 1m, PackagingId: 3)), ErrorType.NotFound);
        await _scenario.DeveFalhar(await Criar(new OrderItemRequest(null, "7890000000062", 1m)), ErrorType.NotFound);
    }

    [Fact]
    public async Task Incluir_QuantidadeEsperadaContaEmbalagensDaqueleLinha()
    {
        Caixa();
        var order = _scenario.PedidoGravado();
        var handler = new AddOrderItemHandler(_scenario.Orders, _scenario.Base.Companies, _scenario.Base.Products,
            _scenario.Base.Blocks, _scenario.Base.UnitOfWork, OrderScenario.Logger<AddOrderItemHandler>());

        Task<Result<OrderResponse>> Incluir(decimal expected)
            => handler.Handle(new AddOrderItemCommand(5,
                new(1, null, 1m, ExpectedQuantity: expected, PackagingId: 3)), CancellationToken.None);

        Assert.True((await Incluir(0m)).IsSuccess);
        Assert.Equal(ErrorType.Conflict, (await Incluir(0m)).ErrorType);
        Assert.True((await Incluir(1m)).IsSuccess);
        Assert.Equal([2m, 12m], order.OrderItems.Select(i => i.Quantity));
    }

    [Fact]
    public async Task Receber_ForaDoMultiplo_DeveRecusarSemBaixarEstoque()
    {
        _scenario.Catalog[0].SetSaleMultiple(6);
        _scenario.PedidoGravado();

        var result = await Receber(20m);

        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Contains("de 6 em 6", result.Error);
        Assert.Contains("faltam 4", result.Error);
        Assert.Empty(_scenario.Base.Stock.Movements);
    }

    [Fact]
    public async Task Receber_MultiploSomaAvulsoECaixa_EBaixaEmUnidades()
    {
        Caixa();
        _scenario.Catalog[0].SetSaleMultiple(8);
        var order = _scenario.PedidoGravado();
        order.AddItem(1, 1m, 60m, 0m, new SalePackage(3, "Caixa com 6", 6));

        var result = await Receber(80m);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(2m, _scenario.Base.Stock.Stocks.Single(s => s.ProductId == 1).Quantity);
        Assert.Equal([-2m, -6m], _scenario.Base.Stock.Movements.Select(m => m.Quantity).OrderByDescending(q => q));
    }
}
