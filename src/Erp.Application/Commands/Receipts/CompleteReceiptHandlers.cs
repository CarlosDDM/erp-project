using MediatR;
using Erp.Application.Commands.Users;
using Erp.Application.DTOs.Responses;
using Erp.Application.Interfaces;
using Erp.Application.Rules;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.Rules;
using Erp.Domain.ValueObjects;

namespace Erp.Application.Commands.Receipts;

/// <summary>Único caminho que põe uma nota no estoque: as compras e os movimentos saem daqui, na mesma gravação.</summary>
public sealed class CompleteReceiptHandler(ReceiptActions actions, IGoodsReceiptRepository receipts,
    ICompanyRepository companies, IProductRepository products, ISupplierPurchasingRepository purchases,
    IProductBlockRepository blocks, ISystemOptionsRepository options, IStockLedger ledger)
    : IRequestHandler<CompleteReceiptCommand, Result<ReceiptResponse>>
{
    public Task<Result<ReceiptResponse>> Handle(CompleteReceiptCommand command, CancellationToken ct)
        => actions.RunAsync(command.Id, command.UserId, command.Version,
            receipt => CompleteAsync(receipt, command.UserId, ct), ct);

    private async Task<Result> CompleteAsync(GoodsReceipt receipt, int userId, CancellationToken ct)
    {
        var (general, store) = await options.FindAsync(receipt.CompanyId, ct);
        var withoutCount = !GoodsRules.CheckGoods(general, store);
        var allowed = receipt.ValidateCompletion(withoutCount);

        if (allowed.IsFailure)
            return allowed;

        var company = await companies.ValidateCompanyAsync(receipt.CompanyId, ct);

        if (company.IsFailure)
            return company;

        var entering = await EnteringAsync(receipt, ct);

        if (entering.IsFailure)
            return entering;

        var ids = entering.Value!.Select(e => e.ProductId).ToList();
        var catalog = (await products.ListByIdsAsync(ids, ct)).ToDictionary(p => p.Id);

        foreach (var (productId, quantity, _, _) in entering.Value!)
        {
            if (!catalog.TryGetValue(productId, out var product))
                return Result.Fail("Um produto da nota foi excluído do cadastro. Ele não pode entrar no estoque.",
                    ErrorType.Conflict);

            var valid = product.ValidateQuantity(quantity);

            if (valid.IsFailure)
                return valid;
        }

        var unblocked = await blocks.ValidateStockEntryAllowedAsync(receipt.CompanyId, ids, ct);

        if (unblocked.IsFailure)
            return unblocked;

        var previous = (await ledger.FindStocksAsync(receipt.CompanyId, ids, ct))
            .ToDictionary(s => s.ProductId, s => s.Cost);
        var costs = receipt.Costs().ToLookup(c => c.Item.ProductId);
        var reason = receipt.Number.Length > 0 ? $"Nota {receipt.Number}" : "Entrada sem número de nota";
        var changes = new List<StockChange>();
        var entries = new List<GoodsReceiptEntry>();

        foreach (var (productId, quantity, onNote, surplusCost) in entering.Value!)
        {
            var costed = new List<(decimal Quantity, StockCost Cost)>();

            void Enter(decimal units, SupplierPurchasing? purchasing, StockCost? cost)
            {
                if (cost is not null)
                    costed.Add((units, cost));

                if (purchasing is not null)
                    purchases.Add(purchasing);

                changes.Add(new StockChange(receipt.CompanyId, productId, userId, StockMovementType.Purchase, units)
                {
                    Purchasing = purchasing,
                    Cost = cost,
                    Reason = reason
                });
            }

            if (onNote > 0)
            {
                // Falta: o custo por unidade continua o da nota, e cada valor é proporcional ao que entrou.
                var lines = costs[productId].ToList();
                var expected = lines.Sum(l => l.Item.Units);

                decimal Share(decimal total)
                    => decimal.Round(total * onNote / expected, 2, MidpointRounding.AwayFromZero);

                var purchasing = SupplierPurchasing.ForReceipt(receipt.Id, receipt.CompanyId, receipt.SupplierId,
                    productId, userId, onNote, Share(lines.Sum(l => l.Item.Total)), Share(lines.Sum(l => l.Discount)),
                    Share(lines.Sum(l => l.Freight)), Share(lines.Sum(l => l.AddedTaxes)),
                    Share(lines.Sum(l => l.RecoverableTaxes)));

                // Uma fração tão pequena que o custo arredonda para zero entra sem custo.
                if (purchasing.UnitCost.Real > 0 && purchasing.UnitCost.Net > 0)
                    Enter(onNote, purchasing, purchasing.UnitCost);
                else
                    Enter(onNote, null, null);
            }

            var surplus = quantity - onNote;

            if (surplus > 0)
            {
                var amount = decimal.Round(surplus * (surplusCost ?? 0), 2, MidpointRounding.AwayFromZero);
                var informed = surplusCost is decimal c ? new StockCost(c, c) : null;

                Enter(surplus,
                    amount > 0
                        ? SupplierPurchasing.ForReceipt(receipt.Id, receipt.CompanyId, receipt.SupplierId, productId,
                            userId, surplus, amount, 0, 0, 0, 0)
                        : null,
                    informed);
            }

            var units = costed.Sum(c => c.Quantity);
            var average = units == 0
                ? null
                : new StockCost(
                    decimal.Round(costed.Sum(c => c.Quantity * c.Cost.Real) / units, StockCost.Decimals,
                        MidpointRounding.AwayFromZero),
                    decimal.Round(costed.Sum(c => c.Quantity * c.Cost.Net) / units, StockCost.Decimals,
                        MidpointRounding.AwayFromZero));

            entries.Add(new GoodsReceiptEntry(productId, quantity, units, average, previous.GetValueOrDefault(productId)));
        }

        var applied = await ledger.ApplyAsync(changes, ct);

        return applied.IsFailure ? applied : receipt.Complete(userId, entries, withoutCount);
    }

    /// <summary>Quanto de cada produto entra, quanto disso a nota cobre e o custo informado para o resto.</summary>
    private async Task<Result<List<(int ProductId, decimal Quantity, decimal OnNote, decimal? SurplusCost)>>>
        EnteringAsync(GoodsReceipt receipt, CancellationToken ct)
    {
        // Sem conferência, entra o que a nota diz.
        if (receipt.Status == GoodsReceiptStatus.Draft)
            return Result<List<(int, decimal, decimal, decimal?)>>.Ok(receipt.Items
                .GroupBy(i => i.ProductId)
                .Select(g => (g.Key, g.Sum(i => i.Units), g.Sum(i => i.Units), (decimal?)null))
                .ToList());

        var reads = (await receipts.ListReadsAsync(receipt.Id, ct)).Where(r => r.Round == receipt.Round);
        var lines = ReceiptDifferences.Lines(receipt.Items.ToList(), reads, receipt.CurrentDecisions);

        if (lines.Any(l => !l.IsResolved))
            return Result<List<(int, decimal, decimal, decimal?)>>.Fail(
                "Resolva todas as diferenças antes de concluir.", ErrorType.Conflict);

        return Result<List<(int, decimal, decimal, decimal?)>>.Ok(lines
            .Where(l => l.ProductId is not null && l.Decision?.Action != ReceiptDecisionAction.Return && l.Good > 0)
            .Select(l => (l.ProductId!.Value, l.Good, Math.Min(l.Good, l.Expected), l.Decision?.UnitCost))
            .ToList());
    }
}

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
