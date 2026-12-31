using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Commands.Users.DisableUser;
using Erp.Application.Commands.Users.EnableUser;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Tests.Users;

public sealed class DisableEnableUserHandlerTests
{
    private readonly User _user = UserTestData.Usuario();
    private readonly IUnitOfWork _unitOfWork = UserTestData.UnitOfWork();
    private readonly DisableUserHandler _disable;
    private readonly EnableUserHandler _enable;

    public DisableEnableUserHandlerTests()
    {
        var repository = UserTestData.Repository(_user);
        _disable = new DisableUserHandler(repository, _unitOfWork, Substitute.For<ILogger<DisableUserHandler>>());
        _enable = new EnableUserHandler(repository, _unitOfWork, Substitute.For<ILogger<EnableUserHandler>>());
    }

    private Task<Result> Desabilitar(int id = 1) => _disable.Handle(new DisableUserCommand(id), CancellationToken.None);

    private Task<Result> Habilitar(int id = 1) => _enable.Handle(new EnableUserCommand(id), CancellationToken.None);

    private Task NaoDeveSalvar()
        => _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());

    [Fact]
    public async Task Disable_Habilitado_DeveSalvar()
    {
        Assert.True((await Desabilitar()).IsSuccess);
        Assert.True(_user.IsDisabled);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Enable_Desabilitado_DeveSalvar()
    {
        _user.Disable();

        Assert.True((await Habilitar()).IsSuccess);
        Assert.False(_user.IsDisabled);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Disable_JaDesabilitado_DeveRetornarErro()
    {
        _user.Disable();

        Assert.True((await Desabilitar()).IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Enable_JaHabilitado_DeveRetornarErro()
    {
        Assert.True((await Habilitar()).IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task DisableEnable_Inexistente_DeveRetornarNotFound()
    {
        Assert.Equal(ErrorType.NotFound, (await Desabilitar(9)).ErrorType);
        Assert.Equal(ErrorType.NotFound, (await Habilitar(9)).ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Disable_FalhaAoSalvar_DeveRepassarErro()
    {
        UserTestData.FalharAoSalvar(_unitOfWork);

        Assert.Equal(ErrorType.Conflict, (await Desabilitar()).ErrorType);
    }

    [Fact]
    public async Task Enable_FalhaAoSalvar_DeveRepassarErro()
    {
        _user.Disable();
        UserTestData.FalharAoSalvar(_unitOfWork);

        Assert.Equal(ErrorType.Conflict, (await Habilitar()).ErrorType);
    }
}
