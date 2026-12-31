using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Application.Queries.Companies.FindCompany;

namespace Erp.Application.Tests.Companies;

public sealed class FindCompanyHandlerTests
{
    private readonly ICompanyRepository _repository = Substitute.For<ICompanyRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FindCompanyHandler _handler;

    public FindCompanyHandlerTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(Result.Ok());
        _handler = new FindCompanyHandler(_repository, Substitute.For<ILogger<FindCompanyHandler>>());
    }

    [Fact]
    public async Task Handle_EmpresaExistente_DeveRetornarSucesso()
    {
        _repository.FirstOrDefaultAsync(1, Arg.Any<CancellationToken>()).Returns(CompanyTestData.Matriz());

        var result = await _handler.Handle(new FindCompanyQuery(1), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value!.Id);
        Assert.Null(result.Value.Address);
    }

    [Fact]
    public async Task Handle_EmpresaInexistente_DeveRetornarNotFound()
    {
        var result = await _handler.Handle(new FindCompanyQuery(1), CancellationToken.None);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }
}
