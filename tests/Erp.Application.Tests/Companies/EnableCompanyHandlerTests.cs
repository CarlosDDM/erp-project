using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Application.Commands.Companies.EnableCompany;

namespace Erp.Application.Tests.Companies;

public sealed class EnableCompanyHandlerTests
{
    private readonly ICompanyRepository _repository = Substitute.For<ICompanyRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly EnableCompanyHandler _handler;

    public EnableCompanyHandlerTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(Result.Ok());
        _handler = new EnableCompanyHandler(_repository, _unitOfWork, Substitute.For<ILogger<EnableCompanyHandler>>());
    }

    private Company Existente(Company company)
    {
        _repository.FindForUpdateAsync(company.Id, Arg.Any<CancellationToken>()).Returns(company);
        return company;
    }

    private Task<Result> Executar(int id)
        => _handler.Handle(new EnableCompanyCommand(id), CancellationToken.None);

    [Fact]
    public async Task Handle_EmpresaInexistente_DeveRetornarNotFound()
    {
        var result = await Executar(5);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        await NaoDeveSalvar();
    }

    private Company Desabilitada(Company company)
    {
        company.DisableCompany();
        return Existente(company);
    }

    [Fact]
    public async Task Handle_FilialDeMatrizAtiva_DeveHabilitar()
    {
        var company = Desabilitada(CompanyTestData.Filial());
        _repository.FirstOrDefaultAsync(1, Arg.Any<CancellationToken>()).Returns(CompanyTestData.Matriz());

        var result = await Executar(2);

        Assert.True(result.IsSuccess);
        Assert.False(company.IsDisabled);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_FilialDeMatrizDesabilitada_DeveRetornarErro()
    {
        Desabilitada(CompanyTestData.Filial());
        var matriz = CompanyTestData.Matriz();
        matriz.DisableCompany();
        _repository.FirstOrDefaultAsync(1, Arg.Any<CancellationToken>()).Returns(matriz);

        var result = await Executar(2);

        Assert.True(result.IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_JaHabilitada_DeveRetornarErro()
    {
        Existente(CompanyTestData.Matriz());

        var result = await Executar(1);

        Assert.True(result.IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_FalhaAoSalvar_DeveRepassarErro()
    {
        Desabilitada(CompanyTestData.Matriz());
        FalharAoSalvar();

        var result = await Executar(1);

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    private void FalharAoSalvar()
        => _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Result.Fail("Conflito.", ErrorType.Conflict));

    private Task NaoDeveSalvar()
        => _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
}
