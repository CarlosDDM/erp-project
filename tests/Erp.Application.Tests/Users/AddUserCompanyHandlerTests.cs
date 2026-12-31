using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Commands.Users.AddUserCompany;
using Erp.Application.DTOs.Responses;
using Erp.Application.Tests.Companies;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Tests.Users;

public sealed class AddUserCompanyHandlerTests
{
    private readonly User _user = UserTestData.Usuario();
    private readonly ICompanyRepository _companies = Substitute.For<ICompanyRepository>();
    private readonly IRoleRepository _roles = Substitute.For<IRoleRepository>();
    private readonly IUnitOfWork _unitOfWork = UserTestData.UnitOfWork();
    private readonly Company _filial = CompanyTestData.Filial();
    private readonly AddUserCompanyHandler _handler;

    public AddUserCompanyHandlerTests()
    {
        var role = UserTestData.Perfil();
        _companies.FirstOrDefaultAsync(2, Arg.Any<CancellationToken>()).Returns(_filial);
        _roles.FirstOrDefaultAsync(1, Arg.Any<CancellationToken>()).Returns(role);
        _handler = new AddUserCompanyHandler(UserTestData.Repository(_user), _companies, _roles, _unitOfWork,
            Substitute.For<ILogger<AddUserCompanyHandler>>());
    }

    private Task<Result<UserResponse>> Executar(int userId = 1, int companyId = 2, int roleId = 1)
        => _handler.Handle(new AddUserCompanyCommand(userId, companyId, roleId), CancellationToken.None);

    private Task NaoDeveSalvar()
        => _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());

    [Fact]
    public async Task Handle_DadosValidos_DeveVincular()
    {
        var result = await Executar();

        Assert.True(result.IsSuccess);
        Assert.Equal(2, _user.UserCompanies.Count);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UsuarioInexistente_DeveRetornarNotFound()
    {
        var result = await Executar(userId: 9);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_JaVinculado_DeveRetornarConflict()
    {
        var result = await Executar(companyId: 1);

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_EmpresaInexistente_DeveRetornarNotFound()
    {
        var result = await Executar(companyId: 9);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_EmpresaDesabilitada_DeveRetornarErro()
    {
        _filial.DisableCompany();

        var result = await Executar();

        Assert.True(result.IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_PerfilInexistente_DeveRetornarNotFound()
    {
        var result = await Executar(roleId: 9);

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
