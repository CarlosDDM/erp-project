using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.ReadModels;

namespace Erp.Application.DTOs.Responses;

public sealed record StockBalanceResponse(int CompanyId, int ProductId, decimal Quantity)
{
    public static StockBalanceResponse From(Stock stock) => new(stock.CompanyId, stock.ProductId, stock.Quantity);
}

public sealed record StockResponse(
    int Id,
    int CompanyId,
    string CompanyName,
    int ProductId,
    string ProductName,
    string? Barcode,
    decimal Quantity,
    DateTime CreatedAt,
    DateTime? UpdatedAt
)
{
    public static StockResponse From(StockBalance stock) => new(
        stock.Id,
        stock.CompanyId,
        stock.CompanyName,
        stock.ProductId,
        stock.ProductName,
        stock.Barcode,
        stock.Quantity,
        stock.CreatedAt,
        stock.UpdatedAt);
}

public sealed record StockMovementResponse(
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
    DateTime CreatedAt
)
{
    public static StockMovementResponse From(StockMovementDetail movement) => new(
        movement.Id,
        movement.CompanyId,
        movement.CompanyName,
        movement.ProductId,
        movement.ProductName,
        movement.UserId,
        movement.UserName,
        movement.Type,
        movement.Quantity,
        movement.OrderId,
        movement.DevolutionId,
        movement.TransferId,
        movement.PurchasingId,
        movement.Reason,
        movement.CreatedAt);
}
