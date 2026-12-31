using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Queries.Users.FindAllUser;
using Erp.Domain.Common;
using Erp.Domain.Entities;

namespace Erp.Application.Tests.Users;

public sealed class FindAllUserHandlerTests
{
    [Fact]
    public async Task Handle_ComFiltros_DeveRepassarERetornarPagina()
    {
        var repository = UserTestData.Repository();
        repository.ListAllAsync(2, 10, 1, true, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<User>([UserTestData.Usuario()], 2, 10, 11));
        var handler = new FindAllUserHandler(repository, Substitute.For<ILogger<FindAllUserHandler>>());

        var result = await handler.Handle(
            new FindAllUserQuery { Page = 2, PageSize = 10, CompanyId = 1, IncludeDisabled = true },
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(11, result.Value!.TotalCount);
        Assert.Single(Assert.Single(result.Value.Items).Companies);
    }
}
