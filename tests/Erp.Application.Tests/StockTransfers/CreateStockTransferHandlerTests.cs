using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Commands.StockTransfers.CreateStockTransfer;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Tests.Stocks;
using Erp.Application.Tests.Users;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Tests.StockTransfers;

public sealed class CreateStockTransferHandlerTests
{
    private readonly StockScenario _scenario = new();
    private readonly IStockTransferRepository _repository = StockTransferTestData.Repository();

    public CreateStockTransferHandlerTests()
        => _repository.FindDetailAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(StockTransferTestData.Detalhe());

    private Task<Result<StockTransferResponse>> Executar(int from = 1, int to = 2, int userId = 1,
        params StockTransferItemRequest[] items)
        => new CreateStockTransferHandler(_repository, _scenario.Companies, _scenario.Products, _scenario.Users,
                _scenario.Blocks, _scenario.UnitOfWork, Substitute.For<ILogger<CreateStockTransferHandler>>())
            .Handle(new CreateStockTransferCommand(from, to, userId, items.Length == 0 ? [new(1, 3m)] : [.. items]),
                CancellationToken.None);

    private async Task DeveFalhar(Result<StockTransferResponse> result, ErrorType type)
    {
        Assert.Equal(type, result.ErrorType);
        Assert.True(result.IsFailure);
        _repository.DidNotReceive().Add(Arg.Any<StockTransfer>());
        await _scenario.NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_DadosValidos_DeveCriarPendenteSemMexerNoEstoque()
    {
        var result = await Executar();

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal("Matriz", result.Value!.FromCompanyName);
        _repository.Received(1).Add(Arg.Is<StockTransfer>(t => t.Status == StockTransferStatus.Pending && t.Items.Count == 1));
        Assert.Empty(_scenario.Stock.Movements);
        await _scenario.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(9, 2, 1)]
    [InlineData(1, 9, 1)]
    [InlineData(1, 2, 9)]
    public async Task Handle_ReferenciaInexistente_DeveRetornarNotFound(int from, int to, int userId)
        => await DeveFalhar(await Executar(from, to, userId), ErrorType.NotFound);

    [Fact]
    public async Task Handle_ProdutoInexistente_DeveRetornarNotFound()
        => await DeveFalhar(await Executar(items: new StockTransferItemRequest(5, 1m)), ErrorType.NotFound);

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Handle_EmpresaDesabilitada_DeveRetornarValidation(int companyId)
    {
        _scenario.DesabilitarEmpresa(companyId);

        await DeveFalhar(await Executar(), ErrorType.Validation);
    }

    [Fact]
    public async Task Handle_UsuarioDesabilitado_DeveRetornarValidation()
    {
        _scenario.DesabilitarUsuario();

        await DeveFalhar(await Executar(), ErrorType.Validation);
    }

    [Fact]
    public async Task Handle_MesmaEmpresa_DeveRetornarValidation()
        => await DeveFalhar(await Executar(1, 1), ErrorType.Validation);

    [Fact]
    public async Task Handle_ProdutoRepetido_DeveRetornarValidation()
        => await DeveFalhar(await Executar(items: [new(1, 1m), new(1, 2m)]), ErrorType.Validation);

    [Fact]
    public async Task Handle_FracaoEmProdutoUnitario_DeveRetornarValidation()
        => await DeveFalhar(await Executar(items: new StockTransferItemRequest(1, 1.5m)), ErrorType.Validation);

    [Fact]
    public async Task Handle_FalhaAoSalvar_DeveRepassarErro()
    {
        UserTestData.FalharAoSalvar(_scenario.UnitOfWork);

        var result = await Executar();

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }
}
