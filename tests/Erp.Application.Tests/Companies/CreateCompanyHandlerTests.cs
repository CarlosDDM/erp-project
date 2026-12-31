using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Services;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Application.Commands.Companies.CreateCompany;

namespace Erp.Application.Tests.Companies;

public sealed class CreateCompanyHandlerTests
{
    private readonly ICompanyRepository _repository = Substitute.For<ICompanyRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly CreateCompanyHandler _handler;

    public CreateCompanyHandlerTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(Result.Ok());
        _handler = new CreateCompanyHandler(_repository, _unitOfWork, new BrazilianUtilsService(), Substitute.For<ILogger<CreateCompanyHandler>>());
    }

    private Task<Result<Erp.Application.DTOs.Responses.CompanyResponse>> Executar(
        CompanyType type = CompanyType.Matriz, string? cnpj = null, int? parentId = null, string name = "Loja")
        => _handler.Handle(new CreateCompanyCommand(name, type, cnpj, parentId), CancellationToken.None);

    private void ComPai(Company pai)
        => _repository.FirstOrDefaultAsync(1, Arg.Any<CancellationToken>()).Returns(pai);

    [Fact]
    public async Task Handle_CnpjComMascara_DeveSalvarNormalizado()
    {
        var result = await Executar(cnpj: " 12.abc.345/01de-35 ");

        Assert.True(result.IsSuccess);
        Assert.Equal("12ABC34501DE35", result.Value!.Cnpj);
        _repository.Received(1).Add(Arg.Is<Company>(c => c.Cnpj == "12ABC34501DE35"));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task Handle_SemCnpj_DeveSalvarNuloSemConsultarDuplicidade(string? cnpj)
    {
        var result = await Executar(cnpj: cnpj);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value!.Cnpj);
        await _repository.DidNotReceive().CnpjExistsAsync(Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_FilialDeMatrizAtiva_DeveRetornarSucesso()
    {
        ComPai(CompanyTestData.Matriz());

        var result = await Executar(CompanyType.Filial, parentId: 1);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value!.ParentCompanyId);
    }

    [Fact]
    public async Task Handle_CnpjInvalido_DeveRetornarErroDeValidacao()
    {
        var result = await Executar(cnpj: "11222333000182");

        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.True(result.IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_NomeVazio_DeveRetornarErro()
    {
        var result = await Executar(name: " ");

        Assert.True(result.IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_MatrizInexistente_DeveRetornarNotFound()
    {
        var result = await Executar(CompanyType.Filial, parentId: 1);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_MatrizDesabilitada_DeveRetornarErro()
    {
        var matriz = CompanyTestData.Matriz();
        matriz.DisableCompany();
        ComPai(matriz);

        var result = await Executar(CompanyType.Filial, parentId: 1);

        Assert.True(result.IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_PaiEhFilial_DeveRetornarErro()
    {
        ComPai(CompanyTestData.Filial(1, 9));

        var result = await Executar(CompanyType.Filial, parentId: 1);

        Assert.True(result.IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_CnpjDuplicado_DeveRetornarConflict()
    {
        _repository.CnpjExistsAsync(CompanyTestData.Cnpj, null, Arg.Any<CancellationToken>()).Returns(true);

        var result = await Executar(cnpj: CompanyTestData.Cnpj);

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_FalhaAoSalvar_DeveRepassarErro()
    {
        FalharAoSalvar();

        var result = await Executar();

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    private void FalharAoSalvar()
        => _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Result.Fail("Conflito.", ErrorType.Conflict));

    private Task NaoDeveSalvar()
        => _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
}
