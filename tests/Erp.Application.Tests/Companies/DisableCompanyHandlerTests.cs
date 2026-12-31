using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Application.Commands.Companies.DisableCompany;

namespace Erp.Application.Tests.Companies;

public sealed class DisableCompanyHandlerTests
{
    private readonly ICompanyRepository _repository = Substitute.For<ICompanyRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly DisableCompanyHandler _handler;

    public DisableCompanyHandlerTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(Result.Ok());
        _handler = new DisableCompanyHandler(_repository, _unitOfWork, Substitute.For<ILogger<DisableCompanyHandler>>());
    }

    private Company Existente(Company company)
    {
        _repository.FindForUpdateAsync(company.Id, Arg.Any<CancellationToken>()).Returns(company);
        return company;
    }

    private Task<Result> Executar(int id)
        => _handler.Handle(new DisableCompanyCommand(id), CancellationToken.None);

    [Fact]
    public async Task Handle_EmpresaInexistente_DeveRetornarNotFound()
    {
        var result = await Executar(5);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_MatrizSemFiliaisAtivas_DeveDesabilitar()
    {
        var company = Existente(CompanyTestData.Matriz());

        var result = await Executar(1);

        Assert.True(result.IsSuccess);
        Assert.True(company.IsDisabled);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_MatrizComFiliaisAtivas_DeveRetornarConflict()
    {
        Existente(CompanyTestData.Matriz());
        _repository.HasActiveBranchesAsync(1, Arg.Any<CancellationToken>()).Returns(true);

        var result = await Executar(1);

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_JaDesabilitada_DeveRetornarErro()
    {
        Existente(CompanyTestData.Matriz()).DisableCompany();

        var result = await Executar(1);

        Assert.True(result.IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_FalhaAoSalvar_DeveRepassarErro()
    {
        Existente(CompanyTestData.Filial());
        FalharAoSalvar();

        var result = await Executar(2);

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    private void FalharAoSalvar()
        => _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Result.Fail("Conflito.", ErrorType.Conflict));

    private Task NaoDeveSalvar()
        => _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
}
