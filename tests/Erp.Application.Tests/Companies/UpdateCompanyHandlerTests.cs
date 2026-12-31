using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Services;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Application.Commands.Companies.UpdateCompany;

namespace Erp.Application.Tests.Companies;

public sealed class UpdateCompanyHandlerTests
{
    private readonly ICompanyRepository _repository = Substitute.For<ICompanyRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly UpdateCompanyHandler _handler;

    public UpdateCompanyHandlerTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(Result.Ok());
        _handler = new UpdateCompanyHandler(_repository, _unitOfWork, new BrazilianUtilsService(), Substitute.For<ILogger<UpdateCompanyHandler>>());
    }

    private Company Existente(Company company)
    {
        _repository.FindForUpdateAsync(company.Id, Arg.Any<CancellationToken>()).Returns(company);
        return company;
    }

    private Task<Result<Erp.Application.DTOs.Responses.CompanyResponse>> Executar(
        int id, CompanyType type = CompanyType.Matriz, string? cnpj = null, int? parentId = null)
        => _handler.Handle(new UpdateCompanyCommand(id, "Novo nome", type, cnpj, parentId), CancellationToken.None);

    [Fact]
    public async Task Handle_ComDadosValidos_DeveAtualizarESalvar()
    {
        Existente(CompanyTestData.Matriz());

        var result = await Executar(1, cnpj: "11.222.333/0001-81");

        Assert.True(result.IsSuccess);
        Assert.Equal("Novo nome", result.Value!.Name);
        Assert.Equal(CompanyTestData.Cnpj, result.Value.Cnpj);
        await _repository.Received(1).CnpjExistsAsync(CompanyTestData.Cnpj, 1, Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_EmpresaInexistente_DeveRetornarNotFound()
    {
        var result = await Executar(5);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_CnpjInvalido_DeveRetornarErro()
    {
        Existente(CompanyTestData.Matriz());

        var result = await Executar(1, cnpj: "123");

        Assert.True(result.IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_CnpjDuplicado_DeveRetornarConflict()
    {
        Existente(CompanyTestData.Matriz());
        _repository.CnpjExistsAsync(CompanyTestData.Cnpj, 1, Arg.Any<CancellationToken>()).Returns(true);

        var result = await Executar(1, cnpj: CompanyTestData.Cnpj);

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_MatrizComFiliaisViraFilial_DeveRetornarConflict()
    {
        Existente(CompanyTestData.Matriz());
        _repository.HasBranchesAsync(1, Arg.Any<CancellationToken>()).Returns(true);

        var result = await Executar(1, CompanyType.Filial, parentId: 3);

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_MatrizSemFiliaisViraFilial_DeveRetornarSucesso()
    {
        Existente(CompanyTestData.Matriz());
        _repository.FirstOrDefaultAsync(3, Arg.Any<CancellationToken>()).Returns(CompanyTestData.Matriz(3));

        var result = await Executar(1, CompanyType.Filial, parentId: 3);

        Assert.True(result.IsSuccess);
        Assert.Equal(CompanyType.Filial, result.Value!.Type);
    }

    [Fact]
    public async Task Handle_NovaMatrizInexistente_DeveRetornarNotFound()
    {
        Existente(CompanyTestData.Filial());

        var result = await Executar(2, CompanyType.Filial, parentId: 8);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_MatrizDeSiMesma_DeveRetornarErro()
    {
        Existente(CompanyTestData.Matriz());

        var result = await Executar(1, CompanyType.Filial, parentId: 1);

        Assert.True(result.IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_FalhaAoSalvar_DeveRepassarErro()
    {
        Existente(CompanyTestData.Matriz());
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
