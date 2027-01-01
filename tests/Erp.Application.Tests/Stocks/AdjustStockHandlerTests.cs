using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Commands.Stocks.AdjustStock;
using Erp.Application.DTOs.Responses;
using Erp.Application.Tests.Users;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.Tests.Stocks;

public sealed class AdjustStockHandlerTests
{
    private readonly StockScenario _scenario = new();

    private Task<Result<StockBalanceResponse>> Executar(decimal quantity = 5m, int companyId = 1, int userId = 1, int productId = 1)
        => new AdjustStockHandler(_scenario.Companies, _scenario.Products, _scenario.Users, _scenario.Ledger,
                _scenario.Blocks, _scenario.UnitOfWork, Substitute.For<ILogger<AdjustStockHandler>>())
            .Handle(new AdjustStockCommand(companyId, productId, userId, quantity, "Inventário"), CancellationToken.None);

    [Fact]
    public async Task Handle_DadosValidos_DeveSalvarERetornarNovoSaldo()
    {
        _scenario.Stock.Com(1, 1, 2m);

        var result = await Executar();

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(7m, result.Value!.Quantity);
        Assert.Equal(StockMovementType.Adjustment, Assert.Single(_scenario.Stock.Movements).Type);
        await _scenario.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(9, 1)]
    [InlineData(1, 9)]
    public async Task Handle_EmpresaOuUsuarioInexistente_DeveRetornarNotFound(int companyId, int userId)
    {
        var result = await Executar(companyId: companyId, userId: userId);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        await _scenario.NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_ProdutoInexistenteOuExcluido_DeveRetornarNotFound()
    {
        _scenario.ComProdutos();

        var result = await Executar();

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        await _scenario.NaoDeveSalvar();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Handle_EmpresaOuUsuarioDesabilitado_DeveRetornarValidation(bool empresa)
    {
        if (empresa)
            _scenario.DesabilitarEmpresa(1);
        else
            _scenario.DesabilitarUsuario();

        var result = await Executar();

        Assert.Equal(ErrorType.Validation, result.ErrorType);
        await _scenario.NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_FracaoEmProdutoUnitario_DeveRetornarValidation()
    {
        var result = await Executar(1.5m);

        Assert.Equal(ErrorType.Validation, result.ErrorType);
        await _scenario.NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_SaldoInsuficiente_DeveRetornarConflict()
    {
        var result = await Executar(-1m);

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        await _scenario.NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_FalhaAoSalvar_DeveRepassarErro()
    {
        UserTestData.FalharAoSalvar(_scenario.UnitOfWork);

        var result = await Executar();

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }
}
