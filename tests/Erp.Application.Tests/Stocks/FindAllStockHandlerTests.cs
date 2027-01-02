using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Queries.Stocks.FindAllStock;
using Erp.Application.Queries.Stocks.FindAllStockMovement;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;

namespace Erp.Application.Tests.Stocks;

public sealed class FindAllStockHandlerTests
{
    private readonly IStockRepository _repository = Substitute.For<IStockRepository>();

    [Fact]
    public async Task Handle_Saldos_DeveRepassarFiltrosEMapearNomes()
    {
        var balance = new StockBalance(1, 1, "Matriz", 2, "Arroz", "12345678", 3m, DateTime.UtcNow, null);
        _repository.ListBalancesAsync(1, 30, 1, 2, "arroz", true, false, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<StockBalance>([balance], 1, 30, 1));

        var result = await new FindAllStockHandler(_repository, Substitute.For<ILogger<FindAllStockHandler>>())
            .Handle(new FindAllStockQuery { CompanyId = 1, ProductId = 2, Search = " arroz ", OnlyAvailable = true },
                CancellationToken.None);

        var item = Assert.Single(result.Value!.Items);
        Assert.Equal("Matriz", item.CompanyName);
        Assert.Equal("Arroz", item.ProductName);
        Assert.Equal(1, result.Value.TotalCount);
    }

    [Fact]
    public async Task Handle_Movimentacoes_DeveConverterDatasParaUtc()
    {
        var movement = new StockMovementDetail(1, 1, "Matriz", 2, "Arroz", 3, "Carlos", StockMovementType.Adjustment,
            1m, null, null, null, null, "Inventário", DateTime.UtcNow);
        _repository.ListMovementsAsync(default, default).ReturnsForAnyArgs(new PagedResult<StockMovementDetail>([movement], 1, 30, 1));
        var from = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.FromHours(-3));

        var result = await new FindAllStockMovementHandler(_repository, Substitute.For<ILogger<FindAllStockMovementHandler>>())
            .Handle(new FindAllStockMovementQuery { From = from, Type = StockMovementType.Adjustment }, CancellationToken.None);

        Assert.Equal("Carlos", Assert.Single(result.Value!.Items).UserName);
        await _repository.Received(1).ListMovementsAsync(1, 30, null, null, StockMovementType.Adjustment,
            Arg.Is<DateTime?>(d => d == new DateTime(2026, 1, 1, 3, 0, 0) && d.Value.Kind == DateTimeKind.Utc),
            null, Arg.Any<CancellationToken>());
    }
}
