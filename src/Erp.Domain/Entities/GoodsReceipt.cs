using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Inputs;
using Erp.Domain.Rules;
using Erp.Domain.ValueObjects;

namespace Erp.Domain.Entities;

/// <summary>
/// A entrada de mercadoria de uma nota de fornecedor. O estoque e o custo só mudam ao concluir; até lá ela é
/// só um documento, que pode passar por conferência.
/// </summary>
public sealed class GoodsReceipt
{
    public const int NumberMaxLength = 20;
    public const int SeriesMaxLength = 3;
    public const int NoteMaxLength = 500;
    public const int ReasonMaxLength = 300;
    public const int MaxItems = 500;
    public const decimal MaxValue = 999_999_999m;

    public int Id { get; private set; }

    /// <summary>Criado pela tela: enviar de novo o mesmo lançamento não cria outra nota.</summary>
    public Guid ClientId { get; private set; }

    public int CompanyId { get; private set; }
    public int SupplierId { get; private set; }

    /// <summary>Sem zeros à esquerda; vazio quando a nota não tem número.</summary>
    public string Number { get; private set; } = string.Empty;

    public string Series { get; private set; } = string.Empty;
    public DateOnly? IssuedOn { get; private set; }
    public DateOnly? ArrivedOn { get; private set; }
    public string? Note { get; private set; }
    public decimal Freight { get; private set; }
    public decimal Discount { get; private set; }

    /// <summary>Impostos que aumentam o custo, como IPI e ICMS-ST.</summary>
    public decimal AddedTaxes { get; private set; }

    /// <summary>Impostos que voltam como crédito.</summary>
    public decimal RecoverableTaxes { get; private set; }

    public GoodsReceiptStatus Status { get; private set; }

    /// <summary>A contagem atual; zero antes de mandar conferir.</summary>
    public int Round { get; private set; }

    public int CreatedByUserId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    /// <summary>Muda a cada ação, para duas pessoas não gravarem uma por cima da outra.</summary>
    public DateTime UpdatedAt { get; private set; }

    public DateTime? SentAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    private readonly List<GoodsReceiptItem> _items = [];
    private readonly List<GoodsReceiptDecision> _decisions = [];
    private readonly List<GoodsReceiptEvent> _events = [];
    private readonly List<GoodsReceiptEntry> _entries = [];

    public IReadOnlyCollection<GoodsReceiptItem> Items => _items.AsReadOnly();
    public IReadOnlyCollection<GoodsReceiptDecision> Decisions => _decisions.AsReadOnly();
    public IReadOnlyCollection<GoodsReceiptEvent> Events => _events.AsReadOnly();
    public IReadOnlyCollection<GoodsReceiptEntry> Entries => _entries.AsReadOnly();

    public decimal ProductsTotal => _items.Sum(i => i.Total);

    /// <summary>O que se paga ao fornecedor. Imposto recuperável já está dentro do preço.</summary>
    public decimal Total => ProductsTotal - Discount + Freight + AddedTaxes;

    /// <summary>Decisões da contagem atual.</summary>
    public IReadOnlyCollection<GoodsReceiptDecision> CurrentDecisions => _decisions.Where(d => d.Round == Round).ToList();

    private GoodsReceipt() { }

    public static Result<GoodsReceipt> Create(Guid clientId, int companyId, int userId, ReceiptHeader header,
        IReadOnlyList<ReceiptItemInput> items)
    {
        if (companyId <= 0)
            return Result<GoodsReceipt>.Fail("Informe a loja.");

        if (userId <= 0)
            return Result<GoodsReceipt>.Fail("Informe quem está lançando.");

        var receipt = new GoodsReceipt
        {
            ClientId = clientId,
            CompanyId = companyId,
            CreatedByUserId = userId,
            CreatedAt = DateTime.UtcNow,
            Status = GoodsReceiptStatus.Draft
        };

        var filled = receipt.Fill(header, items);

        if (filled.IsFailure)
            return Result<GoodsReceipt>.Fail(filled.Error, filled.ErrorType);

        receipt.Record(GoodsReceiptEventType.Created, userId);
        return Result<GoodsReceipt>.Ok(receipt);
    }

    public Result Edit(ReceiptHeader header, IReadOnlyList<ReceiptItemInput> items, int userId)
    {
        if (Status != GoodsReceiptStatus.Draft)
            return Refused("Só é possível alterar uma nota em rascunho.");

        var filled = Fill(header, items);

        if (filled.IsSuccess)
            Record(GoodsReceiptEventType.Edited, userId);

        return filled;
    }

    public Result Send(int userId)
    {
        if (Status != GoodsReceiptStatus.Draft)
            return Refused("Só um rascunho pode ser mandado para conferência.");

        var ready = ValidateReady();

        if (ready.IsFailure)
            return ready;

        Status = GoodsReceiptStatus.AwaitingCount;
        Round = 1;
        SentAt = DateTime.UtcNow;
        Record(GoodsReceiptEventType.Sent, userId);
        return Result.Ok();
    }

    public Result FinishCount(int userId, bool divergent)
    {
        if (Status != GoodsReceiptStatus.AwaitingCount)
            return Refused("Esta nota não está aguardando conferência.");

        Status = divergent ? GoodsReceiptStatus.Divergent : GoodsReceiptStatus.Counted;
        Record(GoodsReceiptEventType.CountFinished, userId);
        return Result.Ok();
    }

    public Result Recount(int userId)
    {
        if (Status is not (GoodsReceiptStatus.Counted or GoodsReceiptStatus.Divergent))
            return Refused("Só uma nota já contada pode voltar para contagem.");

        Status = GoodsReceiptStatus.AwaitingCount;
        Round++;
        Record(GoodsReceiptEventType.RecountRequested, userId);
        return Result.Ok();
    }

    /// <summary>Guarda uma decisão, no lugar da anterior sobre o mesmo item.</summary>
    public Result Resolve(GoodsReceiptDecision decision, string detail)
    {
        if (Status != GoodsReceiptStatus.Divergent)
            return Refused("Só há o que resolver em uma nota com divergência.");

        if (decision.Reason?.Length > ReasonMaxLength)
            return Result.Fail($"O motivo deve ter no máximo {ReasonMaxLength} caracteres.");

        if (decision.UnitCost is decimal cost && (cost <= 0 || cost > MaxValue || decimal.Round(cost, 4) != cost))
            return Result.Fail("O custo deve ser maior que zero, com no máximo 4 casas decimais.");

        _decisions.RemoveAll(d => d.Round == Round && d.ProductId == decision.ProductId && d.Code == decision.Code);
        _decisions.Add(decision);
        Record(GoodsReceiptEventType.DifferenceResolved, decision.UserId, detail);
        return Result.Ok();
    }

    /// <summary>Apaga a decisão de um produto cuja contagem mudou, como ao ligar um código a ele.</summary>
    public void ForgetDecision(int productId) => _decisions.RemoveAll(d => d.Round == Round && d.ProductId == productId);

    /// <param name="userId">Quem conclui.</param>
    /// <param name="entries">O que entrou no estoque.</param>
    /// <param name="withoutCount">Permitido só com a conferência dispensada na loja.</param>
    public Result Complete(int userId, IEnumerable<GoodsReceiptEntry> entries, bool withoutCount)
    {
        var allowed = ValidateCompletion(withoutCount);

        if (allowed.IsFailure)
            return allowed;

        var direct = Status == GoodsReceiptStatus.Draft;
        _entries.AddRange(entries);
        Status = GoodsReceiptStatus.Completed;
        CompletedAt = DateTime.UtcNow;
        Record(GoodsReceiptEventType.Completed, userId, direct ? "Sem conferência." : null);
        return Result.Ok();
    }

    public Result ValidateCompletion(bool withoutCount)
    {
        if (Status == GoodsReceiptStatus.Completed)
            return Refused("Esta entrada já foi concluída.");

        if (Status == GoodsReceiptStatus.Draft)
            return withoutCount ? ValidateReady() : Refused("A mercadoria precisa ser conferida antes de entrar no estoque.");

        return Status is GoodsReceiptStatus.Counted or GoodsReceiptStatus.Divergent
            ? Result.Ok()
            : Refused("Esta nota não pode ser concluída agora.");
    }

    public Result Cancel(int userId, string reason)
    {
        if (Status is GoodsReceiptStatus.Completed or GoodsReceiptStatus.Canceled or GoodsReceiptStatus.Reversed)
            return Refused(Status == GoodsReceiptStatus.Completed
                ? "A entrada já está no estoque: use o estorno."
                : "Esta nota já está encerrada.");

        var valid = ValidateReason(reason);

        if (valid.IsFailure)
            return valid;

        Status = GoodsReceiptStatus.Canceled;
        Record(GoodsReceiptEventType.Canceled, userId, reason.Trim());
        return Result.Ok();
    }

    public Result Reverse(int userId, string reason)
    {
        if (Status != GoodsReceiptStatus.Completed)
            return Refused("Só uma entrada concluída pode ser estornada.");

        var valid = ValidateReason(reason);

        if (valid.IsFailure)
            return valid;

        Status = GoodsReceiptStatus.Reversed;
        Record(GoodsReceiptEventType.Reversed, userId, reason.Trim());
        return Result.Ok();
    }

    /// <summary>
    /// Frete, desconto e impostos divididos entre as linhas na proporção do valor de cada uma; a soma das partes
    /// fecha com a nota, centavo por centavo.
    /// </summary>
    public IReadOnlyList<ReceiptItemCost> Costs()
    {
        var items = _items.OrderBy(i => i.Position).ToList();
        var weights = items.Select(i => i.Total).ToList();
        var discount = Apportion.ByWeight(Discount, weights);
        var freight = Apportion.ByWeight(Freight, weights);
        var added = Apportion.ByWeight(AddedTaxes, weights);
        var recoverable = Apportion.ByWeight(RecoverableTaxes, weights);

        return items
            .Select((item, i) => new ReceiptItemCost(item, discount[i], freight[i], added[i], recoverable[i]))
            .ToList();
    }

    private Result ValidateReady()
    {
        if (_items.Count == 0)
            return Result.Fail("Lance pelo menos um item na nota.");

        return Costs().Any(c => c.Real <= 0 || c.Net <= 0)
            ? Result.Fail("O custo de cada item, depois de desconto e impostos, deve ser maior que zero.")
            : Result.Ok();
    }

    private static Result ValidateReason(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return Result.Fail("Informe o motivo.");

        return reason.Trim().Length > ReasonMaxLength
            ? Result.Fail($"O motivo deve ter no máximo {ReasonMaxLength} caracteres.")
            : Result.Ok();
    }

    private Result Fill(ReceiptHeader header, IReadOnlyList<ReceiptItemInput> items)
    {
        if (header.SupplierId <= 0)
            return Result.Fail("Escolha o fornecedor.");

        var number = NormalizeNumber(header.Number);
        var series = NormalizeNumber(header.Series);
        var note = string.IsNullOrWhiteSpace(header.Note) ? null : header.Note.Trim();

        if (number.Length > NumberMaxLength)
            return Result.Fail($"O número da nota deve ter no máximo {NumberMaxLength} caracteres.");

        if (series.Length > SeriesMaxLength)
            return Result.Fail($"A série deve ter no máximo {SeriesMaxLength} caracteres.");

        if (note?.Length > NoteMaxLength)
            return Result.Fail($"A observação deve ter no máximo {NoteMaxLength} caracteres.");

        decimal[] values = [header.Freight, header.Discount, header.AddedTaxes, header.RecoverableTaxes];

        if (values.Any(v => v < 0 || v > MaxValue || decimal.Round(v, 2) != v))
            return Result.Fail("Frete, desconto e impostos não podem ser negativos e vão até os centavos.");

        if (items.Count > MaxItems)
            return Result.Fail($"A nota pode ter no máximo {MaxItems} itens.");

        foreach (var item in items)
        {
            if (item.ProductId <= 0)
                return Result.Fail("Há um item sem produto.");

            if (item.Quantity <= 0 || item.Quantity > MaxValue || decimal.Round(item.Quantity, 3) != item.Quantity
                || item.Quantity * item.PackageUnits > MaxValue)
                return Result.Fail("A quantidade de cada item deve ser maior que zero, com no máximo 3 casas decimais.");

            if (item.PackagingId is not null && decimal.Truncate(item.Quantity) != item.Quantity)
                return Result.Fail("A quantidade de caixas ou fardos deve ser inteira.");

            if (item.UnitPrice <= 0 || item.UnitPrice > MaxValue || decimal.Round(item.UnitPrice, 6) != item.UnitPrice)
                return Result.Fail("O preço de cada item deve ser maior que zero, com no máximo 6 casas decimais.");

            if (decimal.Round(item.Quantity * item.UnitPrice, 2, MidpointRounding.AwayFromZero) is var total
                && (total <= 0 || total > MaxValue))
                return Result.Fail("O total de um item está fora do limite permitido.");

            if (item.Note?.Trim().Length > GoodsReceiptItem.NoteMaxLength)
                return Result.Fail($"A observação do item deve ter no máximo {GoodsReceiptItem.NoteMaxLength} caracteres.");
        }

        var products = items.Sum(i => decimal.Round(i.Quantity * i.UnitPrice, 2, MidpointRounding.AwayFromZero));

        if (header.Discount > products)
            return Result.Fail("O desconto é maior que o valor dos produtos.");

        SupplierId = header.SupplierId;
        Number = number;
        Series = series;
        IssuedOn = header.IssuedOn;
        ArrivedOn = header.ArrivedOn;
        Note = note;
        Freight = header.Freight;
        Discount = header.Discount;
        AddedTaxes = header.AddedTaxes;
        RecoverableTaxes = header.RecoverableTaxes;
        _items.Clear();
        _items.AddRange(items.Select((input, i) => new GoodsReceiptItem(i, input)));
        UpdatedAt = DateTime.UtcNow;
        return Result.Ok();
    }

    /// <summary>"000123" e "123" são a mesma nota.</summary>
    public static string NormalizeNumber(string? number)
    {
        var text = number?.Trim() ?? string.Empty;

        if (text.Length == 0 || !text.All(char.IsAsciiDigit))
            return text;

        var trimmed = text.TrimStart('0');
        return trimmed.Length == 0 ? "0" : trimmed;
    }

    private void Record(GoodsReceiptEventType type, int userId, string? detail = null)
    {
        _events.Add(new GoodsReceiptEvent(type, userId, detail));
        UpdatedAt = DateTime.UtcNow;
    }

    private static Result Refused(string message) => Result.Fail(message, ErrorType.Conflict);
}
