using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Commands.StockTransfers.CancelStockTransfer;
using Erp.Application.Commands.StockTransfers.ReceiveStockTransfer;
using Erp.Application.Commands.StockTransfers.SendStockTransfer;
using Erp.Application.Tests.Stocks;
using Erp.Application.Tests.Users;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Application.Tests.StockTransfers;

public sealed class StockTransferActionHandlerTests
{
    private readonly StockScenario _scenario = new();

    private Task<Result> Enviar(StockTransfer? transfer, int userId = 1)
        => new SendStockTransferHandler(StockTransferTestData.Repository(transfer), _scenario.Companies, _scenario.Users,
                _scenario.Ledger, _scenario.Blocks, _scenario.UnitOfWork, Substitute.For<ILogger<SendStockTransferHandler>>())
            .Handle(new SendStockTransferCommand(10, userId), CancellationToken.None);

    private Task<Result> Receber(StockTransfer? transfer, int userId = 1)
        => new ReceiveStockTransferHandler(StockTransferTestData.Repository(transfer), _scenario.Users,
                _scenario.Ledger, _scenario.UnitOfWork, Substitute.For<ILogger<ReceiveStockTransferHandler>>())
            .Handle(new ReceiveStockTransferCommand(10, userId), CancellationToken.None);

    private Task<Result> Cancelar(StockTransfer? transfer)
        => new CancelStockTransferHandler(StockTransferTestData.Repository(transfer), _scenario.UnitOfWork,
                Substitute.For<ILogger<CancelStockTransferHandler>>())
            .Handle(new CancelStockTransferCommand(10), CancellationToken.None);

    [Fact]
    public async Task Send_ComSaldo_DeveBaixarDaOrigem()
    {
        var stock = _scenario.Stock.Com(1, 1, 5m);
        var transfer = StockTransferTestData.Transferencia();

        var result = await Enviar(transfer);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(StockTransferStatus.Sent, transfer.Status);
        Assert.Equal(2m, stock.Quantity);
        var movement = Assert.Single(_scenario.Stock.Movements);
        Assert.Equal(StockMovementType.TransferOut, movement.Type);
        Assert.Equal(10, movement.TransferId);
        await _scenario.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Send_SemSaldo_DeveRetornarConflict()
    {
        var result = await Enviar(StockTransferTestData.Transferencia());

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        await _scenario.NaoDeveSalvar();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Send_EmpresaDesabilitada_DeveRetornarValidation(int companyId)
    {
        _scenario.DesabilitarEmpresa(companyId);

        var result = await Enviar(StockTransferTestData.Transferencia());

        Assert.Equal(ErrorType.Validation, result.ErrorType);
        await _scenario.NaoDeveSalvar();
    }

    [Fact]
    public async Task Receive_Enviada_DeveEntrarNoDestinoMesmoComOrigemDesabilitada()
    {
        _scenario.DesabilitarEmpresa(1);
        _scenario.ComProdutos();
        var transfer = StockTransferTestData.Transferencia(StockTransferStatus.Sent);

        var result = await Receber(transfer);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(StockTransferStatus.Received, transfer.Status);
        var stock = Assert.Single(_scenario.Stock.Added);
        Assert.Equal(2, stock.CompanyId);
        Assert.Equal(3m, stock.Quantity);
        Assert.Equal(StockMovementType.TransferIn, Assert.Single(_scenario.Stock.Movements).Type);
        await _scenario.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Cancel_Pendente_DeveCancelarESalvar()
    {
        var transfer = StockTransferTestData.Transferencia();

        var result = await Cancelar(transfer);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(StockTransferStatus.Canceled, transfer.Status);
        await _scenario.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Acoes_Inexistente_DeveRetornarNotFound()
    {
        Assert.Equal(ErrorType.NotFound, (await Enviar(null)).ErrorType);
        Assert.Equal(ErrorType.NotFound, (await Receber(null)).ErrorType);
        Assert.Equal(ErrorType.NotFound, (await Cancelar(null)).ErrorType);
        await _scenario.NaoDeveSalvar();
    }

    [Fact]
    public async Task Acoes_EstadoInvalido_DeveRetornarConflict()
    {
        Assert.Equal(ErrorType.Conflict, (await Enviar(StockTransferTestData.Transferencia(StockTransferStatus.Sent))).ErrorType);
        Assert.Equal(ErrorType.Conflict, (await Receber(StockTransferTestData.Transferencia())).ErrorType);
        Assert.Equal(ErrorType.Conflict, (await Cancelar(StockTransferTestData.Transferencia(StockTransferStatus.Sent))).ErrorType);
        Assert.Empty(_scenario.Stock.Movements);
        await _scenario.NaoDeveSalvar();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Acoes_UsuarioInexistente_DeveRetornarNotFound(bool enviar)
    {
        var result = enviar
            ? await Enviar(StockTransferTestData.Transferencia(), 9)
            : await Receber(StockTransferTestData.Transferencia(StockTransferStatus.Sent), 9);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        await _scenario.NaoDeveSalvar();
    }

    [Fact]
    public async Task Acoes_FalhaAoSalvar_DeveRepassarErro()
    {
        _scenario.Stock.Com(1, 1, 5m);
        UserTestData.FalharAoSalvar(_scenario.UnitOfWork);

        Assert.Equal(ErrorType.Conflict, (await Enviar(StockTransferTestData.Transferencia())).ErrorType);
        Assert.Equal(ErrorType.Conflict, (await Receber(StockTransferTestData.Transferencia(StockTransferStatus.Sent))).ErrorType);
        Assert.Equal(ErrorType.Conflict, (await Cancelar(StockTransferTestData.Transferencia())).ErrorType);
    }
}
