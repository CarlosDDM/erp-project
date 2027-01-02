using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.Rules;

namespace Erp.Application.Commands.Receipts.ResolveDifference;

public sealed class ResolveDifferenceHandler(ReceiptActions actions, IGoodsReceiptRepository receipts,
    IProductRepository products) : IRequestHandler<ResolveDifferenceCommand, Result<ReceiptResponse>>
{
    public Task<Result<ReceiptResponse>> Handle(ResolveDifferenceCommand command, CancellationToken ct)
        => actions.RunAsync(command.Id, command.Data.UserId, command.Data.Version,
            receipt => ResolveAsync(receipt, command.Data, ct), ct);

    private async Task<Result> ResolveAsync(GoodsReceipt receipt, ResolveDifferenceRequest data, CancellationToken ct)
    {
        var reads = (await receipts.ListReadsAsync(receipt.Id, ct)).Where(r => r.Round == receipt.Round);
        var code = data.ProductId is null ? data.Code : null;
        var line = ReceiptDifferences.Lines(receipt.Items.ToList(), reads, receipt.CurrentDecisions)
            .FirstOrDefault(l => l.ProductId == data.ProductId && l.Code == code);

        if (line is null || !line.NeedsDecision)
            return Result.Fail("Não há diferença para resolver neste item.", ErrorType.Conflict);

        var allowed = data.Action switch
        {
            ReceiptDecisionAction.Accept => !line.IsUnidentified && !line.IsExtra,
            ReceiptDecisionAction.Enter => line.IsExtra,
            ReceiptDecisionAction.Return => line.IsExtra || line.IsUnidentified,
            ReceiptDecisionAction.Link => line.IsUnidentified,
            _ => false
        };

        if (!allowed)
            return Result.Fail("Essa escolha não vale para este item.");

        if (data.Action == ReceiptDecisionAction.Accept && string.IsNullOrWhiteSpace(data.Reason))
            return Result.Fail("Informe o motivo para aceitar a diferença.");

        // Custo só para o que a nota não cobre.
        var beyond = line.IsExtra ? line.Good : line.Good - line.Expected;
        var takesCost = data.Action is ReceiptDecisionAction.Accept or ReceiptDecisionAction.Enter && beyond > 0;

        if (data.UnitCost is not null && !takesCost)
            return Result.Fail("O custo só é informado para o que veio além da nota.");

        var productId = data.Action == ReceiptDecisionAction.Link ? data.LinkedProductId : line.ProductId;
        Product? product = null;

        if (productId is int id)
        {
            product = (await products.ListByIdsIncludingDeletedAsync([id], ct)).FirstOrDefault();

            if (product is null || (data.Action == ReceiptDecisionAction.Link && product.IsDeleted))
                return Result.Fail("Produto não encontrado.", ErrorType.NotFound);
        }

        if (data.Action == ReceiptDecisionAction.Link)
        {
            if (product is null)
                return Result.Fail("Escolha o produto deste código.");

            var quantity = product.ValidateQuantity(line.Counted);

            if (quantity.IsFailure)
                return quantity;
        }

        var name = line.IsUnidentified ? $"Código {line.Code}" : product!.Name;
        var said = data.Action switch
        {
            ReceiptDecisionAction.Accept => $"{name}: aceito {line.Good:0.###} (nota {line.Expected:0.###}).",
            ReceiptDecisionAction.Enter => $"{name}: dar entrada em {line.Good:0.###}, fora da nota.",
            ReceiptDecisionAction.Return => $"{name}: devolver.",
            _ => $"{name}: é o produto {product!.Name}."
        };

        if (!string.IsNullOrWhiteSpace(data.Reason))
            said += $" Motivo: {data.Reason.Trim()}";

        var resolved = receipt.Resolve(new GoodsReceiptDecision(line.ProductId, line.Code, data.Action, data.Reason,
            data.UnitCost, data.Action == ReceiptDecisionAction.Link ? product!.Id : null, data.UserId, receipt.Round), said);

        // A contagem do produto ligado mudou: o que se tinha resolvido sobre ele não vale mais.
        if (resolved.IsSuccess && data.Action == ReceiptDecisionAction.Link)
            receipt.ForgetDecision(product!.Id);

        return resolved;
    }
}
