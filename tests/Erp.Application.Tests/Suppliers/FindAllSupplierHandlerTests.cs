using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Services;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using Erp.Application.Queries.Suppliers.FindAllSupplier;

namespace Erp.Application.Tests.Suppliers;

public sealed class FindAllSupplierHandlerTests
{
    private readonly ISupplierRepository _repository = Substitute.For<ISupplierRepository>();
    private readonly FindAllSupplierHandler _handler;

    public FindAllSupplierHandlerTests()
    {
        _handler = new FindAllSupplierHandler(_repository, new BrazilianUtilsService(), Substitute.For<ILogger<FindAllSupplierHandler>>());
    }

    private void ComPagina(string? search, string? cnpjSearch, bool includeDisabled)
        => _repository.ListAllAsync(2, 10, search, cnpjSearch, includeDisabled, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<Supplier>([SupplierTestData.Fornecedor()], 2, 10, 11));

    [Theory]
    [InlineData(" 11.222.333/0001 ", "11.222.333/0001", "112223330001")]
    [InlineData("forne", "forne", "FORNE")]
    [InlineData("  ", null, null)]
    [InlineData(null, null, null)]
    [InlineData("-", "-", null)]
    public async Task Handle_ComBusca_DeveRepassarTermosERetornarPagina(string? informado, string? nome, string? cnpj)
    {
        ComPagina(nome, cnpj, true);

        var result = await _handler.Handle(
            new FindAllSupplierQuery { Page = 2, PageSize = 10, Search = informado, IncludeDisabled = true },
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(11, result.Value!.TotalCount);
        Assert.Single(result.Value.Items);
    }
}
