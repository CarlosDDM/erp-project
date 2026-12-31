using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Commands.Roles.UpdateRole;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Tests.Roles;

public sealed class UpdateRoleHandlerTests
{
    private readonly IRoleRepository _repository = Substitute.For<IRoleRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly Role _role = Role.Create("Caixa").Value!;
    private readonly UpdateRoleHandler _handler;

    public UpdateRoleHandlerTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(Result.Ok());
        _repository.FindForUpdateAsync(1, Arg.Any<CancellationToken>()).Returns(_role);
        _handler = new UpdateRoleHandler(_repository, _unitOfWork, Substitute.For<ILogger<UpdateRoleHandler>>());
    }

    private Task<Result<Erp.Application.DTOs.Responses.RoleResponse>> Executar(int id = 1, string type = "Gerente")
        => _handler.Handle(new UpdateRoleCommand(id, type), CancellationToken.None);

    private Task NaoDeveSalvar()
        => _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());

    [Fact]
    public async Task Handle_DadosValidos_DeveSalvar()
    {
        var result = await Executar();

        Assert.True(result.IsSuccess);
        Assert.Equal("Gerente", result.Value!.Type);
        await _repository.Received(1).TypeExistsAsync("Gerente", 1, Arg.Any<CancellationToken>());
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
    public async Task Handle_NomeInvalido_NaoDeveSalvar()
    {
        var result = await Executar(type: " ");

        Assert.True(result.IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_NomeDuplicado_DeveRetornarConflict()
    {
        _repository.TypeExistsAsync("Gerente", 1, Arg.Any<CancellationToken>()).Returns(true);

        var result = await Executar();

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_FalhaAoSalvar_DeveRepassarErro()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(Result.Fail("Conflito.", ErrorType.Conflict));

        var result = await Executar();

        Assert.Equal("Conflito.", result.Error);
    }
}
