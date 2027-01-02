using Erp.Domain.Enums;

namespace Erp.Domain.ReadModels;

public sealed record ReceiptSummary(
    int Id,
    int CompanyId,
    string CompanyName,
    int SupplierId,
    string SupplierName,
    string Number,
    string Series,
    DateOnly? ArrivedOn,
    DateTime CreatedAt,
    GoodsReceiptStatus Status,
    int ItemCount,
    decimal Total);

/// <summary>Uma nota esperando contagem, sem nada do que ela diz que veio.</summary>
public sealed record CountingSummary(
    int Id,
    string SupplierName,
    string Number,
    DateOnly? ArrivedOn,
    DateTime? SentAt,
    int Round,
    string? StartedBy);
