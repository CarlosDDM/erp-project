using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using Erp.Application.Queries.Suppliers.FindSupplier;

namespace Erp.Application.Tests.Suppliers;

public sealed class FindSupplierHandlerTests
{
    private readonly ISupplierRepository _repository = Substitute.For<ISupplierRepository>();
    private readonly FindSupplierHandler _handler;

    public FindSupplierHandlerTests()
    {
        _handler = new FindSupplierHandler(_repository, Substitute.For<ILogger<FindSupplierHandler>>());
    }

    [Fact]
    public async Task Handle_Existente_DeveRetornarFornecedor()
    {
        _repository.FirstOrDefaultAsync(1, Arg.Any<CancellationToken>()).Returns(SupplierTestData.Fornecedor());

        var result = await _handler.Handle(new FindSupplierQuery(1), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(SupplierTestData.Cnpj, result.Value!.Cnpj);
    }

    [Fact]
    public async Task Handle_Inexistente_DeveRetornarNotFound()
    {
        var result = await _handler.Handle(new FindSupplierQuery(1), CancellationToken.None);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }
}
