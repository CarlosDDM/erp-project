using NSubstitute;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;

namespace Erp.Application.Tests.StockTransfers;

internal static class StockTransferTestData
{
    public static StockTransfer Transferencia(StockTransferStatus status = StockTransferStatus.Pending, decimal quantity = 3m)
    {
        var transfer = StockTransfer.Create(1, 2, 1).Value!;
        transfer.AddItem(1, quantity);
        typeof(StockTransfer).GetProperty(nameof(StockTransfer.Id))!.SetValue(transfer, 10);

        if (status is StockTransferStatus.Sent or StockTransferStatus.Received)
            transfer.Send();

        if (status == StockTransferStatus.Received)
            transfer.Receive();

        if (status == StockTransferStatus.Canceled)
            transfer.Cancel();

        return transfer;
    }

    public static IStockTransferRepository Repository(StockTransfer? transfer = null)
    {
        var repository = Substitute.For<IStockTransferRepository>();
        repository.FindForUpdateAsync(10, Arg.Any<CancellationToken>()).Returns(transfer);
        return repository;
    }

    public static StockTransferDetail Detalhe() => new(
        Resumo(), [new StockTransferItemDetail(1, 1, "Produto 1", null, 3m)]);

    public static StockTransferSummary Resumo() => new(
        10, 1, "Matriz", 2, "Filial", 1, "Carlos", StockTransferStatus.Pending, DateTime.UtcNow, null);
}
