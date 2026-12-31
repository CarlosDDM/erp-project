using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Application.Queries.Companies.FindAllCompany;

namespace Erp.Application.Tests.Companies;

public sealed class FindAllCompanyHandlerTests
{
    private readonly ICompanyRepository _repository = Substitute.For<ICompanyRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FindAllCompanyHandler _handler;

    public FindAllCompanyHandlerTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(Result.Ok());
        _handler = new FindAllCompanyHandler(_repository, Substitute.For<ILogger<FindAllCompanyHandler>>());
    }

    [Fact]
    public async Task Handle_ComFiltros_DeveRepassarERetornarPagina()
    {
        _repository.ListAllAsync(2, 10, CompanyType.Filial, 1, true, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<Company>([CompanyTestData.Filial()], 2, 10, 11));

        var query = new FindAllCompanyQuery
        {
            Page = 2, PageSize = 10, Type = CompanyType.Filial, ParentCompanyId = 1, IncludeDisabled = true
        };

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(11, result.Value!.TotalCount);
        Assert.Equal(2, Assert.Single(result.Value.Items).Id);
    }
}
