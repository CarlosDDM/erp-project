using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.DTOs.Responses;
using Erp.Application.Services;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using Erp.Application.Commands.Suppliers.UpdateSupplier;

namespace Erp.Application.Tests.Suppliers;

public sealed class UpdateSupplierHandlerTests
{
    private readonly ISupplierRepository _repository = Substitute.For<ISupplierRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly UpdateSupplierHandler _handler;

    public UpdateSupplierHandlerTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(Result.Ok());
        _handler = new UpdateSupplierHandler(_repository, _unitOfWork, new BrazilianUtilsService(), Substitute.For<ILogger<UpdateSupplierHandler>>());
    }

    private Task<Result<SupplierResponse>> Executar(string name = "Novo nome", string cnpj = SupplierTestData.Cnpj)
        => _handler.Handle(
            new UpdateSupplierCommand(1, name, cnpj, SupplierTestData.Telefone, SupplierTestData.Email), CancellationToken.None);

    private void ComFornecedor()
        => _repository.FindForUpdateAsync(1, Arg.Any<CancellationToken>()).Returns(SupplierTestData.Fornecedor());

    [Fact]
    public async Task Handle_DadosValidos_DeveAtualizarESalvar()
    {
        ComFornecedor();

        var result = await Executar();

        Assert.True(result.IsSuccess);
        Assert.Equal("Novo nome", result.Value!.Name);
        await _repository.Received(1).CnpjExistsAsync(SupplierTestData.Cnpj, 1, Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Inexistente_DeveRetornarNotFound()
    {
        var result = await Executar();

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Theory]
    [InlineData(" ", SupplierTestData.Cnpj)]
    [InlineData("Nome", "")]
    [InlineData("Nome", "11222333000182")]
    public async Task Handle_DadoInvalido_DeveRetornarErro(string name, string cnpj)
    {
        ComFornecedor();

        var result = await Executar(name, cnpj);

        Assert.Equal(ErrorType.Validation, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_CnpjDeOutroFornecedor_DeveRetornarConflict()
    {
        ComFornecedor();
        _repository.CnpjExistsAsync(SupplierTestData.Cnpj, 1, Arg.Any<CancellationToken>()).Returns(true);

        var result = await Executar();

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_FalhaAoSalvar_DeveRepassarErro()
    {
        ComFornecedor();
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
