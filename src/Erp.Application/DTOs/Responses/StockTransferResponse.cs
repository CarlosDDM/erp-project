using Erp.Domain.Enums;
using Erp.Domain.ReadModels;

namespace Erp.Application.DTOs.Responses;

public sealed record StockTransferItemResponse(int Id, int ProductId, string ProductName, string? Barcode, decimal Quantity)
{
    public static StockTransferItemResponse From(StockTransferItemDetail item) =>
        new(item.Id, item.ProductId, item.ProductName, item.Barcode, item.Quantity);
}

public sealed record StockTransferSummaryResponse(
    int Id,
    int FromCompanyId,
    string FromCompanyName,
    int ToCompanyId,
    string ToCompanyName,
    int UserId,
    string UserName,
    StockTransferStatus Status,
    DateTime CreatedAt,
    DateTime? UpdatedAt
)
{
    public static StockTransferSummaryResponse From(StockTransferSummary transfer) => new(
        transfer.Id,
        transfer.FromCompanyId,
        transfer.FromCompanyName,
        transfer.ToCompanyId,
        transfer.ToCompanyName,
        transfer.UserId,
        transfer.UserName,
        transfer.Status,
        transfer.CreatedAt,
        transfer.UpdatedAt);
}

public sealed record StockTransferResponse(
    int Id,
    int FromCompanyId,
    string FromCompanyName,
    int ToCompanyId,
    string ToCompanyName,
    int UserId,
    string UserName,
    StockTransferStatus Status,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    List<StockTransferItemResponse> Items
)
{
    public static StockTransferResponse From(StockTransferDetail detail) => new(
        detail.Transfer.Id,
        detail.Transfer.FromCompanyId,
        detail.Transfer.FromCompanyName,
        detail.Transfer.ToCompanyId,
        detail.Transfer.ToCompanyName,
        detail.Transfer.UserId,
        detail.Transfer.UserName,
        detail.Transfer.Status,
        detail.Transfer.CreatedAt,
        detail.Transfer.UpdatedAt,
        detail.Items.Select(StockTransferItemResponse.From).ToList());
}
