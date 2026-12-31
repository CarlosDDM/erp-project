using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.DTOs.Responses;
using Erp.Application.Services;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using Erp.Application.Commands.Suppliers.CreateSupplier;

namespace Erp.Application.Tests.Suppliers;

public sealed class CreateSupplierHandlerTests
{
    private readonly ISupplierRepository _repository = Substitute.For<ISupplierRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly CreateSupplierHandler _handler;

    public CreateSupplierHandlerTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(Result.Ok());
        _handler = new CreateSupplierHandler(_repository, _unitOfWork, new BrazilianUtilsService(), Substitute.For<ILogger<CreateSupplierHandler>>());
    }

    private Task<Result<SupplierResponse>> Executar(
        string name = "Fornecedor", string cnpj = SupplierTestData.Cnpj,
        string phone = SupplierTestData.Telefone, string email = SupplierTestData.Email)
        => _handler.Handle(new CreateSupplierCommand(name, cnpj, phone, email), CancellationToken.None);

    [Fact]
    public async Task Handle_DadosValidos_DeveSalvarNormalizado()
    {
        var result = await Executar(cnpj: " 12.abc.345/01de-35 ", phone: "+55 (11) 98888-7777", email: " A@B.com ");

        Assert.True(result.IsSuccess);
        Assert.Equal("12ABC34501DE35", result.Value!.Cnpj);
        Assert.Equal("11988887777", result.Value.Phone);
        Assert.Equal("a@b.com", result.Value.Email);
        _repository.Received(1).Add(Arg.Is<Supplier>(s => s.Cnpj == "12ABC34501DE35"));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("11222333000182")]
    public async Task Handle_CnpjAusenteOuInvalido_DeveRetornarErroDeValidacao(string? cnpj)
    {
        var result = await Executar(cnpj: cnpj!);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Theory]
    [InlineData(" ", SupplierTestData.Telefone, SupplierTestData.Email)]
    [InlineData("Fornecedor", "123", SupplierTestData.Email)]
    [InlineData("Fornecedor", SupplierTestData.Telefone, "invalido")]
    public async Task Handle_DadoInvalido_DeveRetornarErro(string name, string phone, string email)
    {
        var result = await Executar(name, phone: phone, email: email);

        Assert.Equal(ErrorType.Validation, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_CnpjDuplicado_DeveRetornarConflict()
    {
        _repository.CnpjExistsAsync(SupplierTestData.Cnpj, null, Arg.Any<CancellationToken>()).Returns(true);

        var result = await Executar();

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        _repository.DidNotReceive().Add(Arg.Any<Supplier>());
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_FalhaAoSalvar_DeveRepassarErro()
    {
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
