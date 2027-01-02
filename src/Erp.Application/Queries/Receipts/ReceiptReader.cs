using Erp.Application.DTOs.Responses;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.Rules;
using Erp.Domain.ValueObjects;

namespace Erp.Application.Queries.Receipts;

/// <summary>Monta a nota como o Gerencial a vê: com os nomes, o custo de cada item e a comparação com a contagem.</summary>
public sealed class ReceiptReader(IGoodsReceiptRepository receipts, ICompanyRepository companies,
    ISupplierRepository suppliers, IProductRepository products, IUserRepository users,
    ISystemOptionsRepository options)
{
    public async Task<ReceiptResponse?> ReadAsync(int id, CancellationToken ct)
    {
        var receipt = await receipts.FindForUpdateAsync(id, ct);
        return receipt is null ? null : await ReadAsync(receipt, ct);
    }

    public async Task<ReceiptResponse> ReadAsync(GoodsReceipt receipt, CancellationToken ct)
    {
        var reads = receipt.Round > 0 ? await receipts.ListReadsAsync(receipt.Id, ct) : [];
        var current = reads.Where(r => r.Round == receipt.Round).ToList();
        var decisions = receipt.CurrentDecisions;

        var ids = receipt.Items.Select(i => i.ProductId)
            .Concat(reads.Where(r => r.ProductId is not null).Select(r => r.ProductId!.Value))
            .Concat(decisions.Where(d => d.LinkedProductId is not null).Select(d => d.LinkedProductId!.Value))
            .Distinct()
            .ToList();
        var catalog = (await products.ListByIdsIncludingDeletedAsync(ids, ct)).ToDictionary(p => p.Id);

        var names = new Dictionary<int, string>();
        foreach (var userId in receipt.Events.Select(e => e.UserId)
                     .Concat(decisions.Select(d => d.UserId))
                     .Concat(current.Select(r => r.UserId))
                     .Append(receipt.CreatedByUserId)
                     .Distinct())
            names[userId] = (await users.FirstOrDefaultAsync(userId, ct))?.Name ?? $"Usuário {userId}";

        var company = await companies.FirstOrDefaultAsync(receipt.CompanyId, ct);
        var supplier = await suppliers.FirstOrDefaultAsync(receipt.SupplierId, ct);
        var (general, store) = await options.FindAsync(receipt.CompanyId, ct);

        var costs = receipt.Costs();
        var items = costs
            .Select(c => new ReceiptItemResponse(
                c.Item.ProductId,
                catalog[c.Item.ProductId].Name,
                catalog[c.Item.ProductId].Type,
                c.Item.PackagingId,
                c.Item.PackagingName,
                c.Item.PackageUnits,
                c.Item.Quantity,
                c.Item.UnitPrice,
                c.Item.Total,
                c.Item.Units,
                decimal.Round(c.Real / c.Item.Units, StockCost.Decimals, MidpointRounding.AwayFromZero),
                c.Item.Note))
            .ToList();

        var compared = receipt.Status is GoodsReceiptStatus.Counted or GoodsReceiptStatus.Divergent
            or GoodsReceiptStatus.Completed or GoodsReceiptStatus.Reversed && receipt.Round > 0;

        string NameOf(int? productId, string? code)
            => productId is int p ? catalog[p].Name : $"Não identificado ({code})";

        var lines = !compared
            ? []
            : ReceiptDifferences.Lines(receipt.Items.ToList(), current, decisions)
                .Select(l =>
                {
                    var decision = l.Decision;
                    return new ReceiptLineResponse(l.ProductId, l.Code, NameOf(l.ProductId, l.Code), l.Expected,
                        l.Counted, l.Damaged, l.Good, l.Note,
                        decision is null
                            ? null
                            : new ReceiptDecisionResponse(decision.Action, decision.Reason, decision.UnitCost,
                                names[decision.UserId], decision.CreatedAt),
                        Charge(costs, l));
                })
                .ToList();

        var previous = reads
            .Where(r => r.Round < receipt.Round)
            .GroupBy(r => r.Round)
            .OrderBy(g => g.Key)
            .Select(g => new ReceiptPreviousCountResponse(g.Key, ReceiptDifferences.Count(g)
                .Select(c => new ReceiptPreviousLineResponse(NameOf(c.ProductId, c.Code), c.Counted, c.Damaged))
                .ToList()))
            .ToList();

        return new ReceiptResponse(
            receipt.Id,
            receipt.CompanyId,
            company?.Name ?? string.Empty,
            receipt.SupplierId,
            supplier?.Name ?? string.Empty,
            receipt.Number,
            receipt.Series,
            receipt.IssuedOn,
            receipt.ArrivedOn,
            receipt.Note,
            receipt.Freight,
            receipt.Discount,
            receipt.AddedTaxes,
            receipt.RecoverableTaxes,
            receipt.ProductsTotal,
            receipt.Total,
            receipt.Status,
            receipts.VersionOf(receipt),
            GoodsRules.CheckGoods(general, store),
            names[receipt.CreatedByUserId],
            receipt.CreatedAt,
            current.Select(r => names[r.UserId]).Distinct().ToList(),
            items,
            lines,
            lines.Sum(l => l.Charge),
            previous,
            receipt.Events
                .OrderBy(e => e.CreatedAt)
                .ThenBy(e => e.Id)
                .Select(e => new ReceiptEventResponse(e.Type, names[e.UserId], e.CreatedAt, e.Detail))
                .ToList());
    }

    /// <summary>
    /// Quanto pedir de volta ao fornecedor pelo que faltou ou veio avariado: pelo preço da nota, com o desconto e
    /// os impostos somados, sem o frete.
    /// </summary>
    private static decimal Charge(IReadOnlyList<ReceiptItemCost> costs, ReceiptLine line)
    {
        var product = costs.Where(c => c.Item.ProductId == line.ProductId).ToList();

        if (line.Missing <= 0 || product.Count == 0)
            return 0;

        var value = product.Sum(c => c.Item.Total - c.Discount + c.AddedTaxes);
        var units = product.Sum(c => c.Item.Units);

        return decimal.Round(value * line.Missing / units, 2, MidpointRounding.AwayFromZero);
    }
}
