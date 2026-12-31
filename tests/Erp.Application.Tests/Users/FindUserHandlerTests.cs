using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Queries.Users.FindUser;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Tests.Users;

public sealed class FindUserHandlerTests
{
    private readonly IUserRepository _repository = UserTestData.Repository(UserTestData.Usuario());
    private readonly FindUserHandler _handler;

    public FindUserHandlerTests()
    {
        _handler = new FindUserHandler(_repository, Substitute.For<ILogger<FindUserHandler>>());
    }

    [Fact]
    public async Task Handle_Existente_DeveRetornarComVinculos()
    {
        var result = await _handler.Handle(new FindUserQuery(1), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var link = Assert.Single(result.Value!.Companies);
        Assert.Equal("Matriz", link.CompanyName);
        Assert.Equal("Caixa", link.RoleName);
    }

    [Fact]
    public async Task Handle_Inexistente_DeveRetornarNotFound()
    {
        var result = await _handler.Handle(new FindUserQuery(9), CancellationToken.None);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }
}
