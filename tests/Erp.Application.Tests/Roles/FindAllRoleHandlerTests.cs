using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Queries.Roles.FindAllRole;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Tests.Roles;

public sealed class FindAllRoleHandlerTests
{
    [Fact]
    public async Task Handle_DeveRetornarListaNaOrdemDoRepositorio()
    {
        var repository = Substitute.For<IRoleRepository>();
        repository.ListAllAsync(Arg.Any<CancellationToken>())
            .Returns([Role.Create("Caixa").Value!, Role.Create("Gerente").Value!]);
        var handler = new FindAllRoleHandler(repository, Substitute.For<ILogger<FindAllRoleHandler>>());

        var result = await handler.Handle(new FindAllRoleQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(["Caixa", "Gerente"], result.Value!.Select(r => r.Type));
    }
}
