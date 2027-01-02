using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Inputs;
using Erp.Domain.Rules;
using Erp.Domain.ValueObjects;

namespace Erp.Domain.Tests.Entities;

public sealed class GoodsReceiptTests
{
    private static decimal Exact(double value) => Math.Round((decimal)value, 4);

    private static GoodsReceipt Nota(ReceiptHeader? header = null, params ReceiptItemInput[] items)
        => GoodsReceipt.Create(Guid.NewGuid(), 1, 1, header ?? Header(),
            items.Length == 0 ? [new(1, 3, 2.5m)] : items).Value!;

    private static ReceiptHeader Header(decimal freight = 0, decimal discount = 0, decimal added = 0, decimal recoverable = 0)
        => new(1, "000123", null, null, null, "  ", freight, discount, added, recoverable);

    [Theory]
    [InlineData(100, new[] { 1.0, 1.0, 1.0 }, new[] { 33.34, 33.33, 33.33 })]
    [InlineData(0.01, new[] { 5.0, 5.0 }, new[] { 0.01, 0.0 })]
    [InlineData(90, new[] { 528.0, 636.0, 364.8, 270.0 }, new[] { 26.42, 31.82, 18.25, 13.51 })]
    public void Rateio_FechaExatamenteEmCentavos(double total, double[] weights, double[] expected)
    {
        var parts = Apportion.ByWeight(Exact(total), weights.Select(Exact).ToList());

        Assert.Equal(Exact(total), parts.Sum());
        Assert.Equal(expected.Select(Exact), parts);
    }

    [Fact]
    public void Rateio_DeQualquerValor_NuncaPerdeUmCentavo()
    {
        var random = new Random(7);

        for (var round = 0; round < 500; round++)
        {
            var weights = Enumerable.Range(0, random.Next(1, 40)).Select(_ => random.Next(1, 100000) / 100m).ToList();
            var total = random.Next(0, 1_000_000) / 100m;

            var parts = Apportion.ByWeight(total, weights);

            Assert.Equal(total, parts.Sum());
            Assert.All(parts, p => Assert.Equal(p, decimal.Round(p, 2)));
        }
    }

    [Fact]
    public void Custos_DividemCadaValorDaNota()
    {
        var receipt = Nota(Header(freight: 10, discount: 5, added: 3, recoverable: 2), new(1, 1, 10), new(2, 1, 20));

        var costs = receipt.Costs();

        Assert.Equal(receipt.Total, costs.Sum(c => c.Real));
        Assert.Equal(receipt.Total - 2, costs.Sum(c => c.Net));
        Assert.Equal("123", receipt.Number);
        Assert.Null(receipt.Note);
    }

    [Theory]
    [InlineData(40, 0, 0, 0)]
    [InlineData(0, -1, 0, 0)]
    public void Criar_ValoresInvalidos_Recusa(double discount, double freight, double added, double recoverable)
        => Assert.True(GoodsReceipt.Create(Guid.NewGuid(), 1, 1,
            Header((decimal)freight, (decimal)discount, (decimal)added, (decimal)recoverable), [new(1, 3, 2.5m)]).IsFailure);

    [Fact]
    public void Situacoes_SoAsTransicoesValidas()
    {
        var receipt = Nota();

        Assert.True(receipt.Recount(1).IsFailure);
        Assert.True(receipt.FinishCount(1, false).IsFailure);
        Assert.True(receipt.Reverse(1, "x").IsFailure);
        Assert.True(receipt.Complete(1, [], withoutCount: false).IsFailure);
        Assert.True(receipt.Send(1).IsSuccess);
        Assert.True(receipt.Send(1).IsFailure);
        Assert.True(receipt.Edit(Header(), [new(1, 1, 1)], 1).IsFailure);
        Assert.True(receipt.FinishCount(1, true).IsSuccess);
        Assert.True(receipt.Recount(1).IsSuccess);
        Assert.Equal(2, receipt.Round);
        Assert.True(receipt.FinishCount(1, false).IsSuccess);
        Assert.True(receipt.Complete(1, [], withoutCount: false).IsSuccess);
        Assert.True(receipt.Complete(1, [], withoutCount: false).IsFailure);
        Assert.True(receipt.Cancel(1, "x").IsFailure);
        Assert.True(receipt.Reverse(1, " ").IsFailure);
        Assert.True(receipt.Reverse(1, "Engano").IsSuccess);
        Assert.Equal(GoodsReceiptStatus.Reversed, receipt.Status);
        Assert.True(receipt.Reverse(1, "Engano").IsFailure);
    }

    [Fact]
    public void Mandar_SemItensOuComCustoZerado_Recusa()
    {
        var empty = GoodsReceipt.Create(Guid.NewGuid(), 1, 1, Header(), []).Value!;
        var free = Nota(Header(discount: 7.5m));

        Assert.True(empty.Send(1).IsFailure);
        Assert.True(free.Send(1).IsFailure);
    }

    [Theory]
    // saldo antes, média atual, unidades, custo delas, média anterior, houve entrada depois, média esperada
    [InlineData(15, 3, 10, 4, 2.0, false, 2)]
    [InlineData(40, 4.5, 10, 4, 2.0, true, 4.6667)]
    [InlineData(20, 3, 10, 4, null, false, 2)]
    // A conta daria negativo: a média fica como está.
    [InlineData(11, 1, 10, 4, null, true, 1)]
    // Nada sobra: a média fica como está.
    [InlineData(10, 4, 10, 4, null, true, 4)]
    public void Estorno_AcertaOCustoMedio(double before, double current, double units, double cost, double? previous,
        bool later, double expected)
    {
        var stock = Stock.Create(1, 1, 0).Value!;
        stock.ApplyMovement((decimal)before, new StockCost((decimal)current, (decimal)current));
        stock.ApplyMovement(-(decimal)units);

        stock.ReverseCost((decimal)before, new CostReversal((decimal)units, new StockCost((decimal)cost, (decimal)cost),
            previous is double p ? new StockCost((decimal)p, (decimal)p) : null, later));

        Assert.Equal(Exact(expected), stock.RealCost);
        Assert.Equal(Exact(expected), stock.NetCost);
    }
}
