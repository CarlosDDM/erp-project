using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Commands.Users.ChangeUserPassword;
using Erp.Application.Interfaces;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Tests.Users;

public sealed class ChangeUserPasswordHandlerTests
{
    private readonly User _user = UserTestData.Usuario();
    private readonly IUnitOfWork _unitOfWork = UserTestData.UnitOfWork();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly ChangeUserPasswordHandler _handler;

    public ChangeUserPasswordHandlerTests()
    {
        _hasher.Hash(UserTestData.Senha).Returns("hash-novo");
        _handler = new ChangeUserPasswordHandler(UserTestData.Repository(_user), _unitOfWork, _hasher,
            Substitute.For<ILogger<ChangeUserPasswordHandler>>());
    }

    private Task<Result> Executar(int id = 1, string password = UserTestData.Senha)
        => _handler.Handle(new ChangeUserPasswordCommand(id, password), CancellationToken.None);

    private Task NaoDeveSalvar()
        => _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());

    [Fact]
    public async Task Handle_DadosValidos_DeveSalvarHash()
    {
        var result = await Executar();

        Assert.True(result.IsSuccess);
        Assert.Equal("hash-novo", _user.HashedPassword);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_SenhaCurta_DeveRetornarErro()
    {
        var result = await Executar(password: "1234567");

        Assert.True(result.IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_Inexistente_DeveRetornarNotFound()
    {
        var result = await Executar(id: 9);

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
