using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Commands.Users.ChangeUserCompanyRole;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Tests.Users;

public sealed class ChangeUserCompanyRoleHandlerTests
{
    private readonly User _user = UserTestData.Usuario();
    private readonly IRoleRepository _roles = Substitute.For<IRoleRepository>();
    private readonly IUnitOfWork _unitOfWork = UserTestData.UnitOfWork();
    private readonly ChangeUserCompanyRoleHandler _handler;

    public ChangeUserCompanyRoleHandlerTests()
    {
        var role = UserTestData.Perfil();
        _roles.FirstOrDefaultAsync(2, Arg.Any<CancellationToken>()).Returns(role);
        _handler = new ChangeUserCompanyRoleHandler(UserTestData.Repository(_user), _roles, _unitOfWork,
            Substitute.For<ILogger<ChangeUserCompanyRoleHandler>>());
    }

    private Task<Result<UserResponse>> Executar(int userId = 1, int companyId = 1, int roleId = 2)
        => _handler.Handle(new ChangeUserCompanyRoleCommand(userId, companyId, roleId), CancellationToken.None);

    private Task NaoDeveSalvar()
        => _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());

    [Fact]
    public async Task Handle_DadosValidos_DeveTrocarPerfil()
    {
        var result = await Executar();

        Assert.True(result.IsSuccess);
        Assert.Equal(2, Assert.Single(_user.UserCompanies).RoleId);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(9, 1, 2)]
    [InlineData(1, 9, 2)]
    [InlineData(1, 1, 9)]
    public async Task Handle_Inexistente_DeveRetornarNotFound(int userId, int companyId, int roleId)
    {
        var result = await Executar(userId, companyId, roleId);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_FalhaAoSalvar_DeveRepassarErro()
    {
        UserTestData.FalharAoSalvar(_unitOfWork);

        Assert.Equal(ErrorType.Conflict, (await Executar()).ErrorType);
    }
}
