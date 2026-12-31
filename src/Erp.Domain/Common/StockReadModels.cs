using Erp.Domain.Enums;

namespace Erp.Domain.Common;

public readonly record struct StockKey(int CompanyId, int ProductId);

public sealed record StockBalance(
    int Id,
    int CompanyId,
    string CompanyName,
    int ProductId,
    string ProductName,
    string? Barcode,
    decimal Quantity,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record StockMovementDetail(
    int Id,
    int CompanyId,
    string CompanyName,
    int ProductId,
    string ProductName,
    int UserId,
    string UserName,
    StockMovementType Type,
    decimal Quantity,
    int? OrderId,
    int? DevolutionId,
    int? TransferId,
    int? PurchasingId,
    string? Reason,
    DateTime CreatedAt);

public sealed record StockTransferSummary(
    int Id,
    int FromCompanyId,
    string FromCompanyName,
    int ToCompanyId,
    string ToCompanyName,
    int UserId,
    string UserName,
    StockTransferStatus Status,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record StockTransferItemDetail(
    int Id,
    int ProductId,
    string ProductName,
    string? Barcode,
    decimal Quantity);

public sealed record StockTransferDetail(
    StockTransferSummary Transfer,
    IReadOnlyList<StockTransferItemDetail> Items);
