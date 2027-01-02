using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Responses;

public sealed record ReceiptListResponse(int Id, int CompanyId, string CompanyName, string SupplierName,
    string Number, string Series, DateOnly? ArrivedOn, DateTime CreatedAt, GoodsReceiptStatus Status, int ItemCount,
    decimal Total);

public sealed record ReceiptItemResponse(int ProductId, string ProductName, ProductType ProductType, int? PackagingId,
    string? PackagingName, int PackageUnits, decimal Quantity, decimal UnitPrice, decimal Total, decimal Units,
    decimal UnitCost, string? Note);

public sealed record ReceiptDecisionResponse(ReceiptDecisionAction Action, string? Reason, decimal? UnitCost,
    string UserName, DateTime CreatedAt);

/// <summary>Um produto (ou código não identificado) com a nota ao lado da contagem.</summary>
public sealed record ReceiptLineResponse(int? ProductId, string? Code, string Name, decimal Expected, decimal Counted,
    decimal Damaged, decimal Good, string? Note, ReceiptDecisionResponse? Decision, decimal Charge);

public sealed record ReceiptEventResponse(GoodsReceiptEventType Type, string UserName, DateTime CreatedAt,
    string? Detail);

public sealed record ReceiptPreviousLineResponse(string Name, decimal Counted, decimal Damaged);

/// <summary>Uma contagem que foi pedida de novo.</summary>
public sealed record ReceiptPreviousCountResponse(int Round, List<ReceiptPreviousLineResponse> Lines);

public sealed record ReceiptResponse(
    int Id,
    int CompanyId,
    string CompanyName,
    int SupplierId,
    string SupplierName,
    string Number,
    string Series,
    DateOnly? IssuedOn,
    DateOnly? ArrivedOn,
    string? Note,
    decimal Freight,
    decimal Discount,
    decimal AddedTaxes,
    decimal RecoverableTaxes,
    decimal ProductsTotal,
    decimal Total,
    GoodsReceiptStatus Status,
    uint Version,
    bool CheckGoods,
    string CreatedBy,
    DateTime CreatedAt,
    List<string> CountedBy,
    List<ReceiptItemResponse> Items,
    List<ReceiptLineResponse> Lines,
    decimal ChargeTotal,
    List<ReceiptPreviousCountResponse> PreviousCounts,
    List<ReceiptEventResponse> Events);
