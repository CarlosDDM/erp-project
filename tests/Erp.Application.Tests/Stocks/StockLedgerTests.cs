using Erp.Application.Interfaces;
using Erp.Application.Services;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Application.Tests.Stocks;

public sealed class StockLedgerTests
{
    private readonly FakeStockRepository _repository = new();
    private readonly StockLedger _ledger;

    public StockLedgerTests() => _ledger = new StockLedger(_repository);

    private static StockChange Ajuste(decimal quantity, int productId = 1)
        => new(1, productId, 1, StockMovementType.Adjustment, quantity) { Reason = "Inventário" };

    [Fact]
    public async Task Apply_EntradaSemSaldo_DeveCriarSaldoEMovimentacao()
    {
        var result = await _ledger.ApplyAsync(Ajuste(5m));

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(5m, result.Value!.Quantity);
        Assert.Single(_repository.Added);
        Assert.Equal(5m, Assert.Single(_repository.Movements).Quantity);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Apply_SaldoInsuficiente_DeveRetornarConflictComNomeDoProduto(bool comSaldo)
    {
        if (comSaldo)
            _repository.Com(1, 1, 1m);

        var result = await _ledger.ApplyAsync(Ajuste(-2m));

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        Assert.Contains("Produto 1", result.Error);
        Assert.Empty(_repository.Added);
        Assert.Empty(_repository.Movements);
    }

    [Fact]
    public async Task Apply_MesmoProdutoDuasVezes_DeveReaproveitarOSaldo()
    {
        var result = await _ledger.ApplyAsync([Ajuste(5m), Ajuste(-2m)]);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(3m, Assert.Single(_repository.Added).Quantity);
        Assert.Equal(2, _repository.Movements.Count);
    }

    [Fact]
    public async Task Apply_ChamadasSeguidas_DeveReaproveitarOSaldoAdicionado()
    {
        await _ledger.ApplyAsync(Ajuste(5m));
        var result = await _ledger.ApplyAsync(Ajuste(1m));

        Assert.Equal(6m, result.Value!.Quantity);
        Assert.Single(_repository.Added);
    }

    [Fact]
    public async Task Apply_Lote_DeveBuscarUmaVezEProcessarPorProdutoCrescente()
    {
        _repository.Com(1, 1, 10m);
        _repository.Com(1, 3, 10m);

        var result = await _ledger.ApplyAsync([Ajuste(-1m, 3), Ajuste(4m, 2), Ajuste(-1m, 1)]);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(1, _repository.Searches);
        Assert.Equal([1, 2, 3], _repository.Movements.Select(m => m.ProductId));
    }

    [Fact]
    public async Task Apply_TipoInvalidoParaQuantidade_DeveRetornarValidation()
    {
        var result = await _ledger.ApplyAsync(new StockChange(1, 1, 1, StockMovementType.Sale, 1m) { OrderId = 1 });

        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Empty(_repository.Movements);
    }

    [Fact]
    public async Task Apply_CompraAindaSemId_DeveLigarMovimentacaoAInstancia()
    {
        var purchasing = SupplierPurchasing.Create(1, 1, 1, 1, 2m, 5m).Value!;

        await _ledger.ApplyAsync(new StockChange(1, 1, 1, StockMovementType.Purchase, 2m) { Purchasing = purchasing });

        Assert.Same(purchasing, Assert.Single(_repository.Movements).Purchasing);
    }

    [Fact]
    public async Task Apply_PedidoAindaSemId_DeveLigarMovimentacaoAInstancia()
    {
        _repository.Com(1, 1, 10m);
        var order = Order.Create(1, 1, 10m, OrderStatus.Approved).Value!;

        await _ledger.ApplyAsync(new StockChange(1, 1, 1, StockMovementType.Sale, -1m) { Order = order });

        Assert.Same(order, Assert.Single(_repository.Movements).Order);
    }
}
