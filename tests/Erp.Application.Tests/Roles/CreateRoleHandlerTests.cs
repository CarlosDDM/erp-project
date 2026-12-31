using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Commands.Roles.CreateRole;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Tests.Roles;

public sealed class CreateRoleHandlerTests
{
    private readonly IRoleRepository _repository = Substitute.For<IRoleRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly CreateRoleHandler _handler;

    public CreateRoleHandlerTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(Result.Ok());
        _handler = new CreateRoleHandler(_repository, _unitOfWork, Substitute.For<ILogger<CreateRoleHandler>>());
    }

    private Task<Result<Erp.Application.DTOs.Responses.RoleResponse>> Executar(string type = " Caixa ")
        => _handler.Handle(new CreateRoleCommand(type), CancellationToken.None);

    [Fact]
    public async Task Handle_DadosValidos_DeveSalvarAparado()
    {
        var result = await Executar();

        Assert.True(result.IsSuccess);
        Assert.Equal("Caixa", result.Value!.Type);
        _repository.Received(1).Add(Arg.Is<Role>(r => r.Type == "Caixa"));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_NomeInvalido_NaoDeveSalvar()
    {
        var result = await Executar(" ");

        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.True(result.IsFailure);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_NomeDuplicado_DeveRetornarConflict()
    {
        _repository.TypeExistsAsync("Caixa", null, Arg.Any<CancellationToken>()).Returns(true);

        var result = await Executar();

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_FalhaAoSalvar_DeveRepassarErro()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(Result.Fail("Conflito.", ErrorType.Conflict));

        var result = await Executar();

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        Assert.Equal("Conflito.", result.Error);
    }
}
