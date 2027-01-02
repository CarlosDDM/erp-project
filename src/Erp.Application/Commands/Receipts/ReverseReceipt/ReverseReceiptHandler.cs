using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Application.Interfaces;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.Rules;
using Erp.Domain.ValueObjects;

namespace Erp.Application.Commands.Receipts.ReverseReceipt;

/// <summary>
/// Desfaz uma entrada concluída: tira do estoque o que ela pôs, com um movimento próprio, e acerta o custo médio.
/// Nada é apagado.
/// </summary>
public sealed class ReverseReceiptHandler(ReceiptActions actions, IGoodsReceiptRepository receipts,
    IProductRepository products, IStockLedger ledger)
    : IRequestHandler<ReverseReceiptCommand, Result<ReceiptResponse>>
{
    public Task<Result<ReceiptResponse>> Handle(ReverseReceiptCommand command, CancellationToken ct)
        => actions.RunAsync(command.Id, command.UserId, null,
            receipt => ReverseAsync(receipt, command.UserId, command.Reason, ct), ct);

    private async Task<Result> ReverseAsync(GoodsReceipt receipt, int userId, string reason, CancellationToken ct)
    {
        var reversed = receipt.Reverse(userId, reason);

        if (reversed.IsFailure)
            return reversed;

        var entries = receipt.Entries.Where(e => e.Quantity > 0).ToList();
        var ids = entries.Select(e => e.ProductId).ToList();
        var balances = (await ledger.FindStocksAsync(receipt.CompanyId, ids, ct))
            .ToDictionary(s => s.ProductId, s => s.Quantity);
        var short_ = entries.Where(e => balances.GetValueOrDefault(e.ProductId) < e.Quantity).ToList();

        if (short_.Count > 0)
        {
            var names = (await products.ListByIdsIncludingDeletedAsync(ids, ct)).ToDictionary(p => p.Id, p => p.Name);

            return Result.Fail("Não há saldo para estornar. " + string.Join(' ', short_.Select(e =>
                    $"'{names[e.ProductId]}' tem {balances.GetValueOrDefault(e.ProductId):0.###} e a nota deu entrada em {e.Quantity:0.###}."))
                + " O que já saiu precisa ser acertado por devolução ou ajuste de estoque.", ErrorType.Conflict);
        }

        var later = await receipts.ProductsWithEntryAfterAsync(receipt.CompanyId, ids, receipt.CompletedAt!.Value, ct);
        var text = (receipt.Number.Length > 0 ? $"Estorno da nota {receipt.Number}: " : "Estorno de entrada: ")
            + reason.Trim();

        var applied = await ledger.ApplyAsync(entries
            .Select(e => new StockChange(receipt.CompanyId, e.ProductId, userId, StockMovementType.PurchaseReversal,
                -e.Quantity)
            {
                Reason = text,
                Reversal = e.UnitRealCost is decimal real && e.UnitNetCost is decimal net
                    ? new CostReversal(e.CostedQuantity, new StockCost(real, net),
                        e.PreviousRealCost is decimal pr && e.PreviousNetCost is decimal pn
                            ? new StockCost(pr, pn)
                            : null,
                        later.Contains(e.ProductId))
                    : null
            })
            .ToList(), ct);

        return applied;
    }
}
