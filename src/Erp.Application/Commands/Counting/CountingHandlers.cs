using MediatR;
using Erp.Application.Commands.Users;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Counting;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.Rules;

namespace Erp.Application.Commands.Counting;

using Product = Erp.Domain.Entities.Product;

internal static class CountingRules
{
    public const string Finished = "A contagem desta nota já foi finalizada.";
    public const string Restarted = "Esta nota voltou para contagem. Abra-a de novo.";
    public const string NotFound = "Nota não encontrada.";
}

/// <summary>
/// Grava uma leitura. A mensagem de recusa nunca depende do que a nota diz: qualquer produto do cadastro é
/// contado do mesmo jeito.
/// </summary>
public sealed class RegisterReadHandler(IGoodsReceiptRepository receipts, IProductRepository products,
    IUserRepository users, IUnitOfWork unitOfWork) : IRequestHandler<RegisterReadCommand, Result<CountingReadResponse>>
{
    private const decimal MaxUnits = 999_999_999m;

    public Task<Result<CountingReadResponse>> Handle(RegisterReadCommand command, CancellationToken ct)
        => receipts.WithLockAsync(command.ReceiptId, () => RegisterAsync(command.ReceiptId, command.Data, ct), ct);

    private async Task<Result<CountingReadResponse>> RegisterAsync(int receiptId, CountingReadRequest data,
        CancellationToken ct)
    {
        static Result<CountingReadResponse> Fail(string error, ErrorType type = ErrorType.Validation)
            => Result<CountingReadResponse>.Fail(error, type);

        if (data.Id == Guid.Empty)
            return Fail("Leitura sem identificação.");

        var receipt = await receipts.FindForUpdateAsync(receiptId, ct);

        if (receipt is null)
            return Fail(CountingRules.NotFound, ErrorType.NotFound);

        var reads = await receipts.ListReadsAsync(receiptId, ct);

        // Enviada de novo porque a resposta não chegou: responde o que está gravado, sem somar outra vez.
        if (reads.FirstOrDefault(r => r.Id == data.Id) is { } saved)
            return Result<CountingReadResponse>.Ok(await AnswerAsync(saved.ProductId, saved.Code,
                reads.Where(r => r.Round == saved.Round), ct));

        if (receipt.Status != GoodsReceiptStatus.AwaitingCount)
            return Fail(CountingRules.Finished, ErrorType.Conflict);

        if (data.Round != receipt.Round)
            return Fail(CountingRules.Restarted, ErrorType.Conflict);

        var user = await users.ValidateActiveUserAsync(data.UserId, ct);

        if (user.IsFailure)
            return Fail(user.Error, user.ErrorType);

        var code = data.Code?.Trim() is { Length: > 0 } typed ? typed : null;

        if (code?.Length > GoodsReceiptRead.CodeMaxLength)
            return Fail("O código é longo demais.");

        if (data.Note?.Trim().Length > GoodsReceiptItem.NoteMaxLength)
            return Fail($"A observação deve ter no máximo {GoodsReceiptItem.NoteMaxLength} caracteres.");

        Product? product = null;
        ProductPackaging? packaging = null;

        if (data.ProductId is int id)
        {
            product = await products.FirstOrDefaultAsync(id, ct);

            if (product is null)
                return Fail("Produto não encontrado.", ErrorType.NotFound);
        }
        else if (code is not null)
        {
            product = await products.FirstOrDefaultByBarcodeAsync(code, ct);

            if (product is not null && product.Barcode != code)
                packaging = product.Packagings.FirstOrDefault(p => p.IsActive && p.Barcode == code);
        }
        else
            return Fail("Informe o produto ou o código.");

        // Um código lido, sem dizer quanto, é uma unidade ou uma embalagem.
        var scanned = data.Quantity is null && data.Damaged == 0 && data.Note is null;
        var current = reads
            .Where(r => r.Round == receipt.Round)
            .Where(r => product is null ? r.ProductId is null && r.Code == code : r.ProductId == product.Id)
            .ToList();

        if (scanned && product is { Type: not ProductType.Unit })
            return Result<CountingReadResponse>.Ok(new CountingReadResponse(
                Item(product, code, current), NeedsWeight: true));

        var packages = data.Quantity ?? (scanned ? 1 : 0);

        if (Math.Abs(packages) > MaxUnits || Math.Abs(data.Damaged) > MaxUnits
            || decimal.Round(packages, 3) != packages || decimal.Round(data.Damaged, 3) != data.Damaged)
            return Fail("Quantidade inválida.");

        var units = packages * (packaging?.Units ?? 1);

        if (units == 0 && data.Damaged == 0 && data.Note is null)
            return Fail("Informe a quantidade.");

        if (product is not null && (product.ValidateQuantity(units) is { IsFailure: true } whole
            || (whole = product.ValidateQuantity(data.Damaged)).IsFailure))
            return Fail(whole.Error);

        var total = current.Sum(r => r.Units);
        var damaged = current.Sum(r => r.Damaged);

        if ((data.ExpectedTotal is decimal et && et != total) || (data.ExpectedDamaged is decimal ed && ed != damaged))
            return Fail("Outra pessoa contou este produto enquanto você digitava. Confira o número e tente de novo.",
                ErrorType.Conflict);

        total += units;
        damaged += data.Damaged;

        if (total < 0 || damaged < 0)
            return Fail("A contagem não pode ficar abaixo de zero.");

        if (damaged > total)
            return Fail("Os avariados não podem passar do que foi contado.");

        if (total > MaxUnits)
            return Fail("Quantidade inválida.");

        var read = new GoodsReceiptRead(data.Id, receiptId, receipt.Round, product?.Id, code, units, data.Damaged,
            data.Note, data.UserId, packaging?.Name, packaging?.Units ?? 1);
        receipts.Add(read);

        var written = await unitOfWork.SaveChangesAsync(ct);

        if (written.IsFailure)
            return Fail(written.Error, written.ErrorType);

        current.Add(read);
        return Result<CountingReadResponse>.Ok(new CountingReadResponse(Item(product, code, current), false));
    }

    private async Task<CountingReadResponse> AnswerAsync(int? productId, string? code,
        IEnumerable<GoodsReceiptRead> round, CancellationToken ct)
    {
        var current = round
            .Where(r => productId is null ? r.ProductId is null && r.Code == code : r.ProductId == productId)
            .ToList();
        var product = productId is int id
            ? (await products.ListByIdsIncludingDeletedAsync([id], ct)).FirstOrDefault()
            : null;

        return new CountingReadResponse(Item(product, code, current), false);
    }

    private static CountedItemResponse Item(Product? product, string? code, List<GoodsReceiptRead> reads)
        => CountedItems.From(product?.Id, code, product?.Name, product?.Type, reads);
}

public sealed class FinishCountingHandler(IGoodsReceiptRepository receipts, IUserRepository users,
    IUnitOfWork unitOfWork) : IRequestHandler<FinishCountingCommand, Result>
{
    public Task<Result> Handle(FinishCountingCommand command, CancellationToken ct)
        => receipts.WithLockAsync(command.ReceiptId, () => FinishAsync(command, ct), ct);

    private async Task<Result> FinishAsync(FinishCountingCommand command, CancellationToken ct)
    {
        var receipt = await receipts.FindForUpdateAsync(command.ReceiptId, ct);

        if (receipt is null)
            return Result.Fail(CountingRules.NotFound, ErrorType.NotFound);

        // O mesmo pedido de novo, depois de uma resposta que não chegou.
        if (receipt.Round == command.Round && receipt.Status is GoodsReceiptStatus.Counted
            or GoodsReceiptStatus.Divergent or GoodsReceiptStatus.Completed)
            return Result.Ok();

        if (receipt.Status != GoodsReceiptStatus.AwaitingCount)
            return Result.Fail(CountingRules.Finished, ErrorType.Conflict);

        if (receipt.Round != command.Round)
            return Result.Fail(CountingRules.Restarted, ErrorType.Conflict);

        var user = await users.ValidateActiveUserAsync(command.UserId, ct);

        if (user.IsFailure)
            return user;

        var reads = (await receipts.ListReadsAsync(receipt.Id, ct)).Where(r => r.Round == receipt.Round);
        var divergent = ReceiptDifferences.Lines(receipt.Items.ToList(), reads, receipt.CurrentDecisions)
            .Any(l => l.NeedsDecision);
        var finished = receipt.FinishCount(command.UserId, divergent);

        return finished.IsFailure ? finished : await unitOfWork.SaveChangesAsync(ct);
    }
}
