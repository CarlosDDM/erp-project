using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.Commands.Suppliers;
using Erp.Application.Commands.Users;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Receipts;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Inputs;
using Erp.Domain.Interfaces;
using Erp.Domain.Rules;

namespace Erp.Application.Commands.Receipts;

using Product = Erp.Domain.Entities.Product;

/// <summary>O que todas as ações sobre uma nota já lançada fazem antes e depois.</summary>
public sealed class ReceiptActions(IGoodsReceiptRepository receipts, IUserRepository users, IUnitOfWork unitOfWork,
    ReceiptReader reader, ILogger<ReceiptActions> logger)
{
    private const string Stale = "Outra pessoa alterou esta nota. Confira como ela ficou antes de repetir.";

    /// <param name="id">A nota.</param>
    /// <param name="userId">Quem está fazendo.</param>
    /// <param name="version">A versão que a tela leu; nulo quando a ação vale sobre qualquer uma.</param>
    /// <param name="action">A mudança na nota.</param>
    /// <param name="ct">Cancelamento.</param>
    /// <remarks>Com a nota travada: um segundo pedido espera o primeiro e encontra a nota já mudada.</remarks>
    public Task<Result<ReceiptResponse>> RunAsync(int id, int userId, uint? version,
        Func<GoodsReceipt, Task<Result>> action, CancellationToken ct)
        => receipts.WithLockAsync(id, () => ApplyAsync(id, userId, version, action, ct), ct);

    private async Task<Result<ReceiptResponse>> ApplyAsync(int id, int userId, uint? version,
        Func<GoodsReceipt, Task<Result>> action, CancellationToken ct)
    {
        var receipt = await receipts.FindForUpdateAsync(id, ct);

        if (receipt is null)
            return Fail(Result.Fail("Nota não encontrada.", ErrorType.NotFound));

        var user = await users.ValidateActiveUserAsync(userId, ct);

        if (user.IsFailure)
            return Fail(user);

        if (version is uint seen && seen != receipts.VersionOf(receipt))
            return Fail(Result.Fail(Stale, ErrorType.Conflict));

        var done = await action(receipt);

        if (done.IsFailure)
            return Fail(done);

        var saved = await unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        return Result<ReceiptResponse>.Ok(await reader.ReadAsync(receipt, ct));
    }

    private Result<ReceiptResponse> Fail(Result result)
    {
        logger.LogWarning("Ação na nota recusada: {Error}", result.Error);
        return Result<ReceiptResponse>.Fail(result.Error, result.ErrorType);
    }
}

public sealed class SaveReceiptHandler(IGoodsReceiptRepository receipts, ICompanyRepository companies,
    ISupplierRepository suppliers, IProductRepository products, IUserRepository users, IUnitOfWork unitOfWork,
    ReceiptActions actions, ReceiptReader reader, ILogger<SaveReceiptHandler> logger)
    : IRequestHandler<SaveReceiptCommand, Result<ReceiptResponse>>
{
    private const string Duplicate = "Já existe uma nota deste fornecedor com esse número e série.";

    public async Task<Result<ReceiptResponse>> Handle(SaveReceiptCommand command, CancellationToken ct)
    {
        var data = command.Data;

        if (command.Id is int id)
            return await actions.RunAsync(id, data.UserId, data.Version ?? 0, receipt => EditAsync(receipt, data, ct), ct);

        // O mesmo envio repetido depois de uma resposta que não chegou.
        if (await receipts.FindIdByClientIdAsync(data.ClientId, ct) is int existing)
            return Result<ReceiptResponse>.Ok((await reader.ReadAsync(existing, ct))!);

        var company = await companies.ValidateCompanyAsync(data.CompanyId, ct);

        if (company.IsFailure)
            return Fail(company);

        var user = await users.ValidateActiveUserAsync(data.UserId, ct);

        if (user.IsFailure)
            return Fail(user);

        var checkedData = await ValidateAsync(data, null, ct);

        if (checkedData.IsFailure)
            return Fail(checkedData);

        var (header, items) = checkedData.Value!;
        var created = GoodsReceipt.Create(data.ClientId, data.CompanyId, data.UserId, header, items);

        if (created.IsFailure)
            return Fail(created);

        receipts.Add(created.Value!);
        var saved = await unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        logger.LogInformation("Nota {ReceiptId} lançada", created.Value!.Id);
        return Result<ReceiptResponse>.Ok(await reader.ReadAsync(created.Value!, ct));
    }

    private async Task<Result> EditAsync(GoodsReceipt receipt, SaveReceiptRequest data, CancellationToken ct)
    {
        var checkedData = await ValidateAsync(data, receipt.Id, ct);

        return checkedData.IsFailure
            ? checkedData
            : receipt.Edit(checkedData.Value!.Header, checkedData.Value.Items, data.UserId);
    }

    /// <summary>Fornecedor, produtos, embalagens e número repetido.</summary>
    private async Task<Result<(ReceiptHeader Header, List<ReceiptItemInput> Items)>> ValidateAsync(
        SaveReceiptRequest data, int? ignoreId, CancellationToken ct)
    {
        static Result<(ReceiptHeader, List<ReceiptItemInput>)> Invalid(Result result)
            => Result<(ReceiptHeader, List<ReceiptItemInput>)>.Fail(result.Error, result.ErrorType);

        var supplier = await suppliers.ValidateActiveSupplierAsync(data.SupplierId, ct);

        if (supplier.IsFailure)
            return Invalid(supplier);

        var requested = data.Items ?? [];
        var items = new List<ReceiptItemInput>(requested.Count);
        var catalog = new Dictionary<int, Product?>();

        foreach (var item in requested)
        {
            if (!catalog.TryGetValue(item.ProductId, out var product))
                catalog[item.ProductId] = product = await products.FirstOrDefaultAsync(item.ProductId, ct);

            if (product is null)
                return Invalid(Result.Fail($"Produto {item.ProductId} não encontrado.", ErrorType.NotFound));

            ProductPackaging? packaging = null;

            if (item.PackagingId is int packagingId)
            {
                packaging = product.Packagings.FirstOrDefault(p => p.Id == packagingId);

                if (packaging is null)
                    return Invalid(Result.Fail($"A embalagem informada de '{product.Name}' não existe mais."));
            }

            var quantity = product.ValidateQuantity(item.Quantity * (packaging?.Units ?? 1));

            if (quantity.IsFailure)
                return Invalid(quantity);

            items.Add(new ReceiptItemInput(item.ProductId, item.Quantity, item.UnitPrice, item.Note, packaging?.Id,
                packaging?.Name, packaging?.Units ?? 1));
        }

        var number = GoodsReceipt.NormalizeNumber(data.Number);

        if (number.Length > 0 && await receipts.NumberExistsAsync(data.SupplierId, number,
                GoodsReceipt.NormalizeNumber(data.Series), ignoreId, ct))
            return Invalid(Result.Fail(Duplicate, ErrorType.Conflict));

        var header = new ReceiptHeader(data.SupplierId, data.Number, data.Series, data.IssuedOn, data.ArrivedOn,
            data.Note, data.Freight, data.Discount, data.AddedTaxes, data.RecoverableTaxes);

        return Result<(ReceiptHeader, List<ReceiptItemInput>)>.Ok((header, items));
    }

    private Result<ReceiptResponse> Fail(Result result)
    {
        logger.LogWarning("Falha ao lançar a nota: {Error}", result.Error);
        return Result<ReceiptResponse>.Fail(result.Error, result.ErrorType);
    }
}

public sealed class SendReceiptHandler(ReceiptActions actions)
    : IRequestHandler<SendReceiptCommand, Result<ReceiptResponse>>
{
    public Task<Result<ReceiptResponse>> Handle(SendReceiptCommand command, CancellationToken ct)
        => actions.RunAsync(command.Id, command.UserId, command.Version,
            receipt => Task.FromResult(receipt.Send(command.UserId)), ct);
}

public sealed class RecountReceiptHandler(ReceiptActions actions)
    : IRequestHandler<RecountReceiptCommand, Result<ReceiptResponse>>
{
    public Task<Result<ReceiptResponse>> Handle(RecountReceiptCommand command, CancellationToken ct)
        => actions.RunAsync(command.Id, command.UserId, command.Version,
            receipt => Task.FromResult(receipt.Recount(command.UserId)), ct);
}

public sealed class CancelReceiptHandler(ReceiptActions actions)
    : IRequestHandler<CancelReceiptCommand, Result<ReceiptResponse>>
{
    public Task<Result<ReceiptResponse>> Handle(CancelReceiptCommand command, CancellationToken ct)
        => actions.RunAsync(command.Id, command.UserId, null,
            receipt => Task.FromResult(receipt.Cancel(command.UserId, command.Reason)), ct);
}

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
