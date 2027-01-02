using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Queries.StockTransfers.FindAllStockTransfer;
using Erp.Application.Queries.StockTransfers.FindStockTransfer;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.ReadModels;

namespace Erp.Application.Tests.StockTransfers;

public sealed class FindStockTransferHandlerTests
{
    [Fact]
    public async Task Find_Existente_DeveRetornarItensENomes()
    {
        var repository = StockTransferTestData.Repository();
        repository.FindDetailAsync(10, Arg.Any<CancellationToken>()).Returns(StockTransferTestData.Detalhe());

        var result = await new FindStockTransferHandler(repository, Substitute.For<ILogger<FindStockTransferHandler>>())
            .Handle(new FindStockTransferQuery(10), CancellationToken.None);

        Assert.Equal("Filial", result.Value!.ToCompanyName);
        Assert.Equal("Produto 1", Assert.Single(result.Value.Items).ProductName);
    }

    [Fact]
    public async Task Find_Inexistente_DeveRetornarNotFound()
    {
        var result = await new FindStockTransferHandler(StockTransferTestData.Repository(),
                Substitute.For<ILogger<FindStockTransferHandler>>())
            .Handle(new FindStockTransferQuery(10), CancellationToken.None);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task FindAll_ComFiltros_DeveRepassarEMapear()
    {
        var repository = StockTransferTestData.Repository();
        repository.ListAllAsync(1, 30, 2, StockTransferStatus.Sent, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<StockTransferSummary>([StockTransferTestData.Resumo()], 1, 30, 1));

        var result = await new FindAllStockTransferHandler(repository, Substitute.For<ILogger<FindAllStockTransferHandler>>())
            .Handle(new FindAllStockTransferQuery { CompanyId = 2, Status = StockTransferStatus.Sent }, CancellationToken.None);

        Assert.Equal("Matriz", Assert.Single(result.Value!.Items).FromCompanyName);
        Assert.Equal(1, result.Value.TotalCount);
    }
}
