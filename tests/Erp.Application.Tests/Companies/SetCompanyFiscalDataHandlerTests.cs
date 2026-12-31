using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Application.Commands.Companies.SetCompanyFiscalData;

namespace Erp.Application.Tests.Companies;

public sealed class SetCompanyFiscalDataHandlerTests
{
    private readonly ICompanyRepository _repository = Substitute.For<ICompanyRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly SetCompanyFiscalDataHandler _handler;

    public SetCompanyFiscalDataHandlerTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(Result.Ok());
        _handler = new SetCompanyFiscalDataHandler(_repository, _unitOfWork, Substitute.For<ILogger<SetCompanyFiscalDataHandler>>());
    }

    private void Existente()
        => _repository.FindForUpdateAsync(1, Arg.Any<CancellationToken>()).Returns(CompanyTestData.Matriz());

    private Task<Result<Erp.Application.DTOs.Responses.CompanyResponse>> Executar(string state = "SP", string legalName = "Loja LTDA")
        => _handler.Handle(
            new SetCompanyFiscalDataCommand(1, legalName, "ISENTO", TaxRegime.SimplesNacional, CompanyTestData.Endereco(state)),
            CancellationToken.None);

    [Fact]
    public async Task Handle_ComDadosValidos_DeveSalvarDadosFiscais()
    {
        Existente();

        var result = await Executar();

        Assert.True(result.IsSuccess);
        Assert.Equal("Loja LTDA", result.Value!.LegalName);
        Assert.Equal("SP", result.Value.Address!.State);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_EmpresaInexistente_DeveRetornarNotFound()
    {
        var result = await Executar();

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Theory]
    [InlineData("XX", "Loja LTDA")]
    [InlineData("SP", " ")]
    public async Task Handle_DadosInvalidos_DeveRetornarErro(string state, string legalName)
    {
        Existente();

        var result = await Executar(state, legalName);

        Assert.True(result.IsFailure);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_FalhaAoSalvar_DeveRepassarErro()
    {
        Existente();
        FalharAoSalvar();

        var result = await Executar();

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    private void FalharAoSalvar()
        => _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Result.Fail("Conflito.", ErrorType.Conflict));

    private Task NaoDeveSalvar()
        => _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
}
