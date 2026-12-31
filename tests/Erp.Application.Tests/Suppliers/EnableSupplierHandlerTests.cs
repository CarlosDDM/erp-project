using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using Erp.Application.Commands.Suppliers.EnableSupplier;

namespace Erp.Application.Tests.Suppliers;

public sealed class EnableSupplierHandlerTests
{
    private readonly ISupplierRepository _repository = Substitute.For<ISupplierRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly EnableSupplierHandler _handler;

    public EnableSupplierHandlerTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(Result.Ok());
        _handler = new EnableSupplierHandler(_repository, _unitOfWork, Substitute.For<ILogger<EnableSupplierHandler>>());
    }

    private Task<Result> Executar()
        => _handler.Handle(new EnableSupplierCommand(1), CancellationToken.None);

    private Supplier ComFornecedor()
    {
        var supplier = SupplierTestData.Fornecedor();
        supplier.Disable();
        _repository.FindForUpdateAsync(1, Arg.Any<CancellationToken>()).Returns(supplier);
        return supplier;
    }

    [Fact]
    public async Task Handle_FornecedorValido_DeveAlterarESalvar()
    {
        var supplier = ComFornecedor();

        var result = await Executar();

        Assert.True(result.IsSuccess);
        Assert.False(supplier.IsDisabled);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Inexistente_DeveRetornarNotFound()
    {
        var result = await Executar();

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        await NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_EstadoRepetido_DeveRetornarErro()
    {
        var supplier = ComFornecedor();
        supplier.Enable();

        var result = await Executar();

        Assert.Equal(ErrorType.Validation, result.ErrorType);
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
