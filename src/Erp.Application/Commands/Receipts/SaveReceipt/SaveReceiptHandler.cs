using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.Commands.Suppliers;
using Erp.Application.Commands.Users;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Receipts;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Inputs;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Receipts.SaveReceipt;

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
