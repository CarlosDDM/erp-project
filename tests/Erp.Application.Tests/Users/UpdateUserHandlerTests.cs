using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Commands.Users.UpdateUser;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Tests.Users;

public sealed class UpdateUserHandlerTests
{
    private readonly IUserRepository _repository = UserTestData.Repository(UserTestData.Usuario());
    private readonly IUnitOfWork _unitOfWork = UserTestData.UnitOfWork();
    private readonly UpdateUserHandler _handler;

    public UpdateUserHandlerTests()
    {
        _handler = new UpdateUserHandler(_repository, _unitOfWork, Substitute.For<ILogger<UpdateUserHandler>>());
    }

    private Task<Result<UserResponse>> Executar(int id = 1, string login = "Daniel")
        => _handler.Handle(new UpdateUserCommand(id, "Daniel", login), CancellationToken.None);

    private Task NaoDeveSalvar()
        => _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());

    [Fact]
    public async Task Handle_DadosValidos_DeveSalvar()
    {
        var result = await Executar();

        Assert.True(result.IsSuccess);
        Assert.Equal("daniel", result.Value!.Login);
        Assert.Equal("Matriz", Assert.Single(result.Value.Companies).CompanyName);
        await _repository.Received(1).LoginExistsAsync("daniel", 1, Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Inexistente_DeveRetornarNotFound()
    {
        var result = await Executar(id: 9);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_LoginInvalido_DeveRetornarErro()
    {
        var result = await Executar(login: "da niel");

        Assert.True(result.IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_LoginDuplicado_DeveRetornarConflict()
    {
        _repository.LoginExistsAsync("daniel", 1, Arg.Any<CancellationToken>()).Returns(true);

        var result = await Executar();

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_FalhaAoSalvar_DeveRepassarErro()
    {
        UserTestData.FalharAoSalvar(_unitOfWork);

        Assert.Equal(ErrorType.Conflict, (await Executar()).ErrorType);
    }
}
