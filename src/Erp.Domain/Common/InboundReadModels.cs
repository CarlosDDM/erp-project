using Erp.Domain.Enums;

namespace Erp.Domain.Common;

public sealed record ChannelPaymentDetail(string ExternalCode, OrderPaymentMethod Method);

public sealed record ChannelDetail(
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
    string? ProtectedWebhookSecret,
    DateTime CreatedAt)
{
    public IReadOnlyList<ChannelPaymentDetail> Payments { get; init; } = [];
}

public sealed record InboundSummary(
    int Id,
    int ChannelId,
    string ChannelName,
    int CompanyId,
    string CompanyName,
    string ExternalNumber,
    string? Reference,
    InboundOrderStatus Status,
    ChannelOrderState State,
    bool NeedsReview,
    decimal Total,
    DateTime ReceivedAt,
    DateTime UpdatedAt,
    int? OrderId)
{
    /// <summary>A primeira mensagem de erro ou de conferência, para a lista.</summary>
    public string? Problem { get; init; }
}

public sealed record InboundItemDetail(
    int Line,
    string? ExternalCode,
    string? Sku,
    string? Barcode,
    string? Name,
    decimal Quantity,
    decimal UnitPrice,
    decimal Discount,
    int? ProductId,
    string? ProductName);

public sealed record InboundIssueDetail(
    IntegrationErrorCode Code,
    string Message,
    int? Line,
    int? ProductId,
    bool IsWarning);

public sealed record InboundAttemptDetail(
    DateTime CreatedAt,
    InboundAttemptResult Result,
    IntegrationErrorCode? Code,
    string? Detail);

public sealed record InboundDetail(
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
    List<InboundItemDetail> Items,
    List<InboundIssueDetail> Issues,
    List<InboundAttemptDetail> Attempts);

public sealed record InboundFilter(
    int? CompanyId = null,
    int? ChannelId = null,
    InboundOrderStatus? Status = null,
    bool OnlyProblems = false,
    string? Search = null);

/// <summary>Produto como um canal o enxerga: sem custo nem margem.</summary>
public sealed record ChannelProduct(
    int Id,
    string Name,
    string? Brand,
    string? Barcode,
    ProductType Type,
    decimal? Price,
    decimal Stock,
    bool Blocked,
    bool Deleted,
    DateTime ChangedAt,
    // Vendido só de tantos em tantos (em unidades); nulo é de um em um.
    int? SaleMultiple = null,
    IReadOnlyList<ChannelPackaging>? Packagings = null);

/// <summary>Embalagem à venda: o canal manda o código dela e a quantidade de embalagens.</summary>
public sealed record ChannelPackaging(string Name, int Units, string? Barcode, decimal? Price);
