using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Commands.Users.CreateUser;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Interfaces;
using Erp.Application.Tests.Companies;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Tests.Users;

public sealed class CreateUserHandlerTests
{
    private readonly IUserRepository _repository = UserTestData.Repository();
    private readonly ICompanyRepository _companies = Substitute.For<ICompanyRepository>();
    private readonly IRoleRepository _roles = Substitute.For<IRoleRepository>();
    private readonly IUnitOfWork _unitOfWork = UserTestData.UnitOfWork();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly CreateUserHandler _handler;

    public CreateUserHandlerTests()
    {
        var matriz = CompanyTestData.Matriz();
        var role = UserTestData.Perfil();
        _companies.FirstOrDefaultAsync(1, Arg.Any<CancellationToken>()).Returns(matriz);
        _roles.FirstOrDefaultAsync(1, Arg.Any<CancellationToken>()).Returns(role);
        _hasher.Hash(Arg.Any<string>()).Returns("hash-gerado");
        _handler = new CreateUserHandler(_repository, _companies, _roles, _unitOfWork, _hasher,
            Substitute.For<ILogger<CreateUserHandler>>());
    }

    private Task<Result<UserResponse>> Executar(
        string password = UserTestData.Senha, string login = " Carlos ", params UserCompanyRequest[] links)
        => _handler.Handle(
            new CreateUserCommand("Carlos", login, password, links.Length == 0 ? [new(1, 1)] : [.. links]),
            CancellationToken.None);

    private Task NaoDeveSalvar()
        => _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());

    [Fact]
    public async Task Handle_DadosValidos_DeveSalvarComHashELoginNormalizado()
    {
        var result = await Executar();

        Assert.True(result.IsSuccess);
        Assert.Equal("carlos", result.Value!.Login);
        _repository.Received(1).Add(Arg.Is<User>(u =>
            u.HashedPassword == "hash-gerado" && u.Login == "carlos" && u.UserCompanies.Count == 1));
        await _repository.Received(1).LoginExistsAsync("carlos", null, Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(8)]
    [InlineData(128)]
    public async Task Handle_SenhaNoLimite_DeveRetornarSucesso(int tamanho)
    {
        Assert.True((await Executar(new string('a', tamanho))).IsSuccess);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(129)]
    public async Task Handle_SenhaForaDoLimite_DeveRetornarErro(int tamanho)
    {
        var result = await Executar(new string('a', tamanho));

        Assert.True(result.IsFailure);
        _hasher.DidNotReceive().Hash(Arg.Any<string>());
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_SemEmpresas_DeveRetornarErro()
    {
        var result = await _handler.Handle(
            new CreateUserCommand("Carlos", "carlos", UserTestData.Senha, []), CancellationToken.None);

        Assert.True(result.IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_EmpresaRepetida_DeveRetornarErro()
    {
        var result = await Executar(links: [new(1, 1), new(1, 2)]);

        Assert.True(result.IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_LoginInvalido_DeveRetornarErro()
    {
        var result = await Executar(login: "car los");

        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.True(result.IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_LoginDuplicado_DeveRetornarConflict()
    {
        _repository.LoginExistsAsync("carlos", null, Arg.Any<CancellationToken>()).Returns(true);

        var result = await Executar();

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_EmpresaInexistente_DeveRetornarNotFound()
    {
        var result = await Executar(links: [new(9, 1)]);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_EmpresaDesabilitada_DeveRetornarErro()
    {
        var matriz = CompanyTestData.Matriz();
        matriz.DisableCompany();
        _companies.FirstOrDefaultAsync(1, Arg.Any<CancellationToken>()).Returns(matriz);

        var result = await Executar();

        Assert.True(result.IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_PerfilInexistente_DeveRetornarNotFound()
    {
        var result = await Executar(links: [new(1, 9)]);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_FalhaAoSalvar_DeveRepassarErro()
    {
        UserTestData.FalharAoSalvar(_unitOfWork);

        var result = await Executar();

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    [Fact]
    public void ToString_ComandosERequisicoesComSenha_NaoDeveExporSenha()
    {
        object[] values =
        [
            new CreateUserCommand("Carlos", "carlos", UserTestData.Senha, []),
            new CreateUserRequest("Carlos", "carlos", UserTestData.Senha, []),
            new Erp.Application.Commands.Users.ChangeUserPassword.ChangeUserPasswordCommand(1, UserTestData.Senha),
            new ChangeUserPasswordRequest(UserTestData.Senha)
        ];

        Assert.All(values, v => Assert.DoesNotContain(UserTestData.Senha, v.ToString()));
    }
}
