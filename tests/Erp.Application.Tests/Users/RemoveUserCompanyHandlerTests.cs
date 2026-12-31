using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Commands.Users.RemoveUserCompany;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Tests.Users;

public sealed class RemoveUserCompanyHandlerTests
{
    private readonly User _user = UserTestData.Usuario(1, 1, 2);
    private readonly IUnitOfWork _unitOfWork = UserTestData.UnitOfWork();
    private readonly RemoveUserCompanyHandler _handler;

    public RemoveUserCompanyHandlerTests()
    {
        _handler = new RemoveUserCompanyHandler(UserTestData.Repository(_user), _unitOfWork,
            Substitute.For<ILogger<RemoveUserCompanyHandler>>());
    }

    private Task<Result> Executar(int userId = 1, int companyId = 2)
        => _handler.Handle(new RemoveUserCompanyCommand(userId, companyId), CancellationToken.None);

    private Task NaoDeveSalvar()
        => _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());

    [Fact]
    public async Task Handle_VinculoExistente_DeveRemover()
    {
        Assert.True((await Executar()).IsSuccess);
        Assert.Equal(1, Assert.Single(_user.UserCompanies).CompanyId);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(9, 2)]
    [InlineData(1, 9)]
    public async Task Handle_Inexistente_DeveRetornarNotFound(int userId, int companyId)
    {
        Assert.Equal(ErrorType.NotFound, (await Executar(userId, companyId)).ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_UltimoVinculo_DeveRetornarErro()
    {
        _user.RemoveCompany(1);

        Assert.True((await Executar()).IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_FalhaAoSalvar_DeveRepassarErro()
    {
        UserTestData.FalharAoSalvar(_unitOfWork);

        Assert.Equal(ErrorType.Conflict, (await Executar()).ErrorType);
    }
}
