using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Inputs;

namespace Erp.Domain.Entities;

/// <summary>
/// Um pedido recebido de um canal, guardado antes de qualquer conferência. A venda, quando existe, aponta
/// para ele (<see cref="Order.InboundOrderId"/>), e o banco só aceita uma.
/// </summary>
public sealed class InboundOrder
{
    public const int NumberMaxLength = 60;
    public const int CodeMaxLength = 60;
    public const int NameMaxLength = 200;
    public const int AddressMaxLength = 400;
    public const int MessageMaxLength = 500;

    /// <summary>Quantas vezes uma falha passageira é repetida antes de esperar uma pessoa.</summary>
    public const int MaxAttempts = 8;

    public int Id { get; private set; }
    public int ChannelId { get; private set; }
    public string ExternalNumber { get; private set; } = string.Empty;

    /// <summary>O número que a loja vê no canal, quando difere do identificador.</summary>
    public string? Reference { get; private set; }

    public InboundOrderStatus Status { get; private set; }
    public ChannelOrderState State { get; private set; }
    public DateTime? ExternalUpdatedAt { get; private set; }

    /// <summary>Corpo do último aviso que valeu.</summary>
    public string Payload { get; private set; } = string.Empty;
    public string PayloadHash { get; private set; } = string.Empty;

    /// <summary>Resumo do que vira venda: itens, valores e pagamento.</summary>
    public string ContentHash { get; private set; } = string.Empty;

    /// <summary>O resumo do conteúdo que virou a venda.</summary>
    public string? SoldContentHash { get; private set; }

    public string? BuyerName { get; private set; }
    public string? BuyerContact { get; private set; }
    public string? BuyerAddress { get; private set; }
    public string Currency { get; private set; } = "BRL";
    public string? PaymentCode { get; private set; }
    public decimal Total { get; private set; }
    public decimal Shipping { get; private set; }
    public decimal Fees { get; private set; }

    /// <summary>O que não deu para ler do corpo.</summary>
    public string? Problem { get; private set; }

    /// <summary>Aviso do canal que não impede a venda, como um reembolso parcial.</summary>
    public string? ChannelWarning { get; private set; }

    public bool PriceApproved { get; private set; }

    /// <summary>Alguém precisa conferir à mão: o sistema não resolve sozinho.</summary>
    public bool NeedsReview { get; private set; }

    public int AttemptCount { get; private set; }
    public DateTime? NextAttemptAt { get; private set; }
    public DateTime ReceivedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? ProcessedAt { get; private set; }

    private readonly List<InboundOrderItem> _items = [];
    private readonly List<InboundOrderIssue> _issues = [];
    private readonly List<InboundOrderAttempt> _attempts = [];

    public IReadOnlyCollection<InboundOrderItem> Items => _items.AsReadOnly();
    public IReadOnlyCollection<InboundOrderIssue> Issues => _issues.AsReadOnly();
    public IReadOnlyCollection<InboundOrderAttempt> Attempts => _attempts.AsReadOnly();

    private InboundOrder() { }

    public static InboundOrder Receive(int channelId, IncomingOrder incoming, DateTime now)
    {
        var order = new InboundOrder
        {
            ChannelId = channelId,
            ExternalNumber = incoming.Number,
            ReceivedAt = now,
            UpdatedAt = now,
            ExternalUpdatedAt = incoming.UpdatedAt ?? (incoming.OnlyState ? now : null),
            State = incoming.State,
            Payload = incoming.Payload,
            PayloadHash = Hash(incoming.Payload),
            Status = InboundOrderStatus.Received
        };

        if (!incoming.OnlyState)
            order.Replace(incoming);

        return order;
    }

    /// <summary>
    /// Aplica uma nova entrega do mesmo número. Devolve se algo mudou e precisa ser gravado. Entrega repetida não
    /// muda nada; atrasada só fica registrada; e só volta para a fila o que mudou de conteúdo ou de situação.
    /// </summary>
    public bool Apply(IncomingOrder incoming, DateTime now)
    {
        var payloadHash = Hash(incoming.Payload);

        if (!incoming.OnlyState && payloadHash == PayloadHash && incoming.State == State)
            return false;

        if (incoming.OnlyState)
        {
            if (State == incoming.State)
                return false;

            // O aviso de exclusão não traz data: o que foi enviado antes dele não pode reviver o pedido.
            ExternalUpdatedAt = ExternalUpdatedAt > now ? ExternalUpdatedAt : now;
            State = incoming.State;
            UpdatedAt = now;
            Requeue();
            return true;
        }

        if (!incoming.Restored && incoming.UpdatedAt is DateTime at && ExternalUpdatedAt is DateTime last
            && (at < last || (at == last && incoming.State < State)))
        {
            AddAttempt(InboundAttemptResult.Ignored, null, "Chegou um aviso atrasado, mais antigo que o já aplicado.", now);
            UpdatedAt = now;
            return true;
        }

        var previousContent = ContentHash;
        var previousState = State;
        var previousWarning = ChannelWarning;

        State = incoming.State;
        ExternalUpdatedAt = incoming.UpdatedAt ?? ExternalUpdatedAt;
        Payload = incoming.Payload;
        PayloadHash = payloadHash;
        UpdatedAt = now;
        Replace(incoming);

        var changed = previousContent != ContentHash || previousState != State || previousWarning != ChannelWarning;

        if (previousContent != ContentHash)
            PriceApproved = false;

        // Recusado continua recusado; o cancelamento no canal é a única novidade que interessa.
        if (changed && (Status != InboundOrderStatus.Rejected || State == ChannelOrderState.Canceled))
            Requeue();

        return true;
    }

    private void Replace(IncomingOrder incoming)
    {
        Reference = incoming.Reference;
        BuyerName = incoming.BuyerName;
        BuyerContact = incoming.BuyerContact;
        BuyerAddress = incoming.BuyerAddress;
        Currency = incoming.Currency;
        PaymentCode = incoming.PaymentCode;
        Total = incoming.Total;
        Shipping = incoming.Shipping;
        Fees = incoming.Fees;
        Problem = incoming.Problem;
        ChannelWarning = incoming.Warning;

        var items = incoming.Items ?? [];
        var content = Hash(JsonSerializer.Serialize(new { items, Total, Shipping, Fees, PaymentCode, Currency, Problem }));

        if (content == ContentHash)
            return;

        ContentHash = content;
        _items.Clear();
        _items.AddRange(items.Select((item, index) => new InboundOrderItem(index + 1, item)));
    }

    private void Requeue()
    {
        Status = InboundOrderStatus.Received;
        AttemptCount = 0;
        NextAttemptAt = null;
    }

    /// <summary>Encerra um processamento: a situação nova, o que houve de errado e o registro da tentativa.</summary>
    public void Finish(InboundOrderStatus status, InboundAttemptResult result, IReadOnlyCollection<InboundOrderIssue> issues,
        DateTime now, string? detail = null, bool needsReview = false)
    {
        Status = status;
        NeedsReview = needsReview;
        NextAttemptAt = null;
        AttemptCount = 0;
        ProcessedAt = now;
        UpdatedAt = now;
        _issues.Clear();
        _issues.AddRange(issues);

        var first = issues.FirstOrDefault(i => !i.IsWarning) ?? (needsReview ? issues.FirstOrDefault() : null);
        AddAttempt(result, first?.Code, detail ?? first?.Message, now);
    }

    public void MarkSold() => SoldContentHash = ContentHash;

    /// <summary>
    /// Falha passageira: tenta de novo com espera que dobra. Depois da última, fica com erro esperando alguém.
    /// </summary>
    public void ScheduleRetry(string reason, DateTime now)
    {
        AttemptCount++;
        UpdatedAt = now;

        if (AttemptCount >= MaxAttempts)
        {
            Status = InboundOrderStatus.Failed;
            NextAttemptAt = null;
            _issues.Clear();
            _issues.Add(new InboundOrderIssue(IntegrationErrorCode.TemporaryFailure,
                "O processamento falhou várias vezes seguidas. Mande processar de novo."));
            AddAttempt(InboundAttemptResult.Failed, IntegrationErrorCode.TemporaryFailure, reason, now);
            return;
        }

        NextAttemptAt = now.AddSeconds(Math.Min(300, Math.Pow(2, AttemptCount) / 2));
        AddAttempt(InboundAttemptResult.Retry, IntegrationErrorCode.TemporaryFailure, reason, now);
    }

    public Result Reprocess(DateTime now)
    {
        if (Status is not (InboundOrderStatus.Failed or InboundOrderStatus.Rejected or InboundOrderStatus.Received))
            return Result.Fail("Só um pedido com erro, recusado ou esperando pode ser processado de novo.", ErrorType.Conflict);

        Requeue();
        UpdatedAt = now;
        AddAttempt(InboundAttemptResult.Reprocess, null, "Mandado processar de novo.", now);
        return Result.Ok();
    }

    public Result Approve(string userName, DateTime now)
    {
        if (Status != InboundOrderStatus.AwaitingApproval)
            return Result.Fail("O pedido não está esperando aprovação.", ErrorType.Conflict);

        PriceApproved = true;
        Requeue();
        UpdatedAt = now;
        AddAttempt(InboundAttemptResult.Approved, null, $"Preço aprovado por {userName}.", now);
        return Result.Ok();
    }

    public Result Reject(string userName, string reason, DateTime now)
    {
        if (Status is not (InboundOrderStatus.AwaitingApproval or InboundOrderStatus.Failed))
            return Result.Fail("Só um pedido com erro ou esperando aprovação pode ser recusado.", ErrorType.Conflict);

        reason = reason?.Trim() ?? string.Empty;

        if (reason.Length is 0 or > 300)
            return Result.Fail("Informe o motivo, com até 300 caracteres.");

        Status = InboundOrderStatus.Rejected;
        NextAttemptAt = null;
        NeedsReview = false;
        UpdatedAt = now;
        AddAttempt(InboundAttemptResult.Rejected, null, $"Recusado por {userName}: {reason}", now);
        return Result.Ok();
    }

    public Result Review(string userName, DateTime now)
    {
        if (!NeedsReview)
            return Result.Fail("O pedido não tem nada para conferir.", ErrorType.Conflict);

        NeedsReview = false;
        UpdatedAt = now;
        AddAttempt(InboundAttemptResult.Reviewed, null, $"Conferido por {userName}.", now);
        return Result.Ok();
    }

    /// <summary>A venda deste pedido foi cancelada por alguém no sistema.</summary>
    public void MarkSaleCanceled(DateTime now)
    {
        Status = InboundOrderStatus.Canceled;
        NextAttemptAt = null;
        NeedsReview = false;
        UpdatedAt = now;
        AddAttempt(InboundAttemptResult.Canceled, null, "A venda foi cancelada na loja.", now);
    }

    private void AddAttempt(InboundAttemptResult result, IntegrationErrorCode? code, string? detail, DateTime now)
        => _attempts.Add(new InboundOrderAttempt(result, code, Cut(detail, MessageMaxLength), now));

    public static string? Cut(string? text, int length) => text is null || text.Length <= length ? text : text[..length];

    private static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}

public sealed class InboundOrderItem
{
    public int Id { get; private set; }
    public int InboundOrderId { get; private set; }

    /// <summary>Posição do item no pedido, a partir de 1.</summary>
    public int Line { get; private set; }

    public string? ExternalCode { get; private set; }
    public int? RequestedProductId { get; private set; }
    public string? Sku { get; private set; }
    public string? Barcode { get; private set; }
    public string? Name { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal Discount { get; private set; }

    /// <summary>Produto encontrado na última conferência.</summary>
    public int? ProductId { get; private set; }

    private InboundOrderItem() { }

    internal InboundOrderItem(int line, IncomingItem item)
    {
        Line = line;
        ExternalCode = item.ExternalCode;
        RequestedProductId = item.ProductId;
        Sku = item.Sku;
        Barcode = item.Barcode;
        Name = item.Name;
        Quantity = item.Quantity;
        UnitPrice = item.UnitPrice;
        Discount = item.Discount;
    }

    public void Match(int? productId) => ProductId = productId;
}

/// <summary>Um erro ou aviso da última conferência.</summary>
public sealed class InboundOrderIssue
{
    public int Id { get; private set; }
    public int InboundOrderId { get; private set; }
    public IntegrationErrorCode Code { get; private set; }
    public string Message { get; private set; } = string.Empty;
    public int? Line { get; private set; }
    public int? ProductId { get; private set; }

    /// <summary>Aviso não impede a venda.</summary>
    public bool IsWarning { get; private set; }

    private InboundOrderIssue() { }

    public InboundOrderIssue(IntegrationErrorCode code, string message, int? line = null, int? productId = null,
        bool isWarning = false)
    {
        Code = code;
        Message = InboundOrder.Cut(message, InboundOrder.MessageMaxLength)!;
        Line = line;
        ProductId = productId;
        IsWarning = isWarning;
    }
}

public sealed class InboundOrderAttempt
{
    public int Id { get; private set; }
    public int InboundOrderId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public InboundAttemptResult Result { get; private set; }
    public IntegrationErrorCode? Code { get; private set; }
    public string? Detail { get; private set; }

    private InboundOrderAttempt() { }

    internal InboundOrderAttempt(InboundAttemptResult result, IntegrationErrorCode? code, string? detail, DateTime now)
    {
        Result = result;
        Code = code;
        Detail = detail;
        CreatedAt = now;
    }
}
