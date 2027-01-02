using Erp.Domain.Enums;
using Erp.Domain.ReadModels;

namespace Erp.Application.Integrations;

/// <summary>Um canal como a tela o vê. Nem a chave nem o segredo do webhook saem daqui.</summary>
public sealed record ChannelResponse(
    int Id,
    string Name,
    ChannelType Type,
    int CompanyId,
    string CompanyName,
    int UserId,
    string UserName,
    bool IsDisabled,
    string PublicId,
    string ApiKeyHint,
    bool HasWebhookSecret,
    bool SecretUnreadable,
    IReadOnlyList<ChannelPaymentDetail> Payments,
    DateTime CreatedAt);

/// <summary><c>ApiKey</c> só vem na criação e na troca da chave: depois não há como vê-la.</summary>
public sealed record SavedChannelResponse(int Id, string? ApiKey);

public sealed record InboundItemResponse(
    int Line,
    string? ExternalCode,
    string? Sku,
    string? Barcode,
    string? Name,
    decimal Quantity,
    decimal UnitPrice,
    decimal Discount,
    decimal Total,
    int? ProductId,
    string? ProductName);

public sealed record InboundIssueResponse(
    IntegrationErrorCode Code,
    string Message,
    string Fix,
    int? Line,
    int? ProductId,
    bool IsWarning)
{
    public static InboundIssueResponse From(InboundIssueDetail issue) => new(issue.Code, issue.Message,
        IssueFixes.For(issue.Code), issue.Line, issue.ProductId, issue.IsWarning);
}

/// <summary>Um pedido recebido, para a tela. O corpo original é pedido à parte.</summary>
public sealed record InboundDetailResponse(
    InboundSummary Order,
    string? BuyerName,
    string? BuyerContact,
    string? BuyerAddress,
    string Currency,
    string? PaymentCode,
    decimal Shipping,
    decimal Fees,
    DateTime? ProcessedAt,
    DateTime? NextAttemptAt,
    List<InboundItemResponse> Items,
    List<InboundIssueResponse> Issues,
    List<InboundAttemptDetail> Attempts)
{
    public static InboundDetailResponse From(InboundDetail d) => new(d.Order, d.BuyerName, d.BuyerContact, d.BuyerAddress,
        d.Currency, d.PaymentCode, d.Shipping, d.Fees, d.ProcessedAt, d.NextAttemptAt,
        d.Items.Select(i => new InboundItemResponse(i.Line, i.ExternalCode, i.Sku, i.Barcode, i.Name, i.Quantity,
            i.UnitPrice, i.Discount, decimal.Round(i.Quantity * i.UnitPrice, 2, MidpointRounding.AwayFromZero) - i.Discount,
            i.ProductId, i.ProductName)).ToList(),
        d.Issues.Select(InboundIssueResponse.From).ToList(), d.Attempts);
}

public sealed record InboundPayloadResponse(string Payload);

/// <summary>A situação de um pedido para o serviço que o enviou: sem dados do comprador nem custos.</summary>
public sealed record ExternalOrderResponse(
    string Number,
    InboundOrderStatus Status,
    bool NeedsReview,
    int? SaleId,
    DateTime ReceivedAt,
    DateTime UpdatedAt,
    List<InboundIssueResponse> Errors,
    List<InboundIssueResponse> Warnings)
{
    public static ExternalOrderResponse From(InboundDetail d)
    {
        var issues = d.Issues.Select(InboundIssueResponse.From).ToList();

        return new ExternalOrderResponse(d.Order.ExternalNumber, d.Order.Status, d.Order.NeedsReview, d.Order.OrderId,
            d.Order.ReceivedAt, d.Order.UpdatedAt,
            issues.Where(i => !i.IsWarning).ToList(), issues.Where(i => i.IsWarning).ToList());
    }
}
