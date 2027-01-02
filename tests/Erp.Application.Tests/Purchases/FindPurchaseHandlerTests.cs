using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Queries.Purchases.FindAllPurchase;
using Erp.Application.Queries.Purchases.FindPurchase;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;

namespace Erp.Application.Tests.Purchases;

public sealed class FindPurchaseHandlerTests
{
    private readonly ISupplierPurchasingRepository _repository = Substitute.For<ISupplierPurchasingRepository>();

    [Fact]
    public async Task Handle_CompraExistente_DeveRetornarComTotal()
    {
        _repository.FindDetailAsync(10, Arg.Any<CancellationToken>()).Returns(PurchaseTestData.Detalhe(quantity: 0.5m, unitPrice: 0.25m));
        var handler = new FindPurchaseHandler(_repository, Substitute.For<ILogger<FindPurchaseHandler>>());

        var result = await handler.Handle(new FindPurchaseQuery(10), CancellationToken.None);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal("Fornecedor", result.Value!.SupplierName);
        Assert.Equal(0.13m, result.Value.Total);
    }

    [Fact]
    public async Task Handle_CompraInexistente_DeveRetornarNotFound()
    {
        var handler = new FindPurchaseHandler(_repository, Substitute.For<ILogger<FindPurchaseHandler>>());

        var result = await handler.Handle(new FindPurchaseQuery(99), CancellationToken.None);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task HandleListagem_ComFiltros_DeveRepassarDatasEmUtc()
    {
        var from = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.FromHours(-3));
        var utc = new DateTime(2026, 1, 1, 3, 0, 0, DateTimeKind.Utc);
        _repository.ListAllAsync(2, 5, 1, 2, 3, utc, null, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<PurchaseDetail>([PurchaseTestData.Detalhe()], 2, 5, 6));
        var handler = new FindAllPurchaseHandler(_repository, Substitute.For<ILogger<FindAllPurchaseHandler>>());

        var result = await handler.Handle(
            new FindAllPurchaseQuery { Page = 2, PageSize = 5, CompanyId = 1, SupplierId = 2, ProductId = 3, From = from },
            CancellationToken.None);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(6, result.Value!.TotalCount);
        Assert.Equal(7.50m, Assert.Single(result.Value.Items).Total);
    }
}
