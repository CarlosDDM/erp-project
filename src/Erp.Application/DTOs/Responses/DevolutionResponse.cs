using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Responses;

public sealed record DevolutionItemResponse(
    int Id,
    int OrderItemId,
    int ProductId,
    string ProductName,
    string? Barcode,
    decimal Quantity,
    bool ReturnToStock,
    decimal RefundAmount,
    DevolutionItemStatus Status,
    DateTime CreatedAt);

/// <summary>RefundTotal soma apenas os itens aprovados. É só o valor registrado, sem estorno financeiro.</summary>
public sealed record DevolutionResponse(
    int Id,
    int OrderId,
    int CompanyId,
    string CompanyName,
    int UserId,
    string UserName,
    string? Reason,
    decimal RefundTotal,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    List<DevolutionItemResponse> Items)
{
    public static DevolutionResponse From(DevolutionDetail detail)
    {
        var devolution = detail.Devolution;

        var items = detail.Items
            .Select(i => new DevolutionItemResponse(i.Id, i.OrderItemId, i.ProductId, i.ProductName, i.Barcode,
                i.Quantity, i.ReturnToStock, i.RefundAmount, i.Status, i.CreatedAt))
            .ToList();

        return new DevolutionResponse(devolution.Id, devolution.OrderId, devolution.CompanyId, devolution.CompanyName,
            devolution.UserId, devolution.UserName, devolution.Reason, devolution.RefundTotal, devolution.CreatedAt,
            devolution.UpdatedAt, items);
    }
}

public sealed record DevolutionSummaryResponse(
    int Id,
    int OrderId,
    int CompanyId,
    string CompanyName,
    int UserId,
    string UserName,
    string? Reason,
    decimal RefundTotal,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static DevolutionSummaryResponse From(DevolutionSummary devolution) => new(devolution.Id, devolution.OrderId,
        devolution.CompanyId, devolution.CompanyName, devolution.UserId, devolution.UserName, devolution.Reason,
        devolution.RefundTotal, devolution.CreatedAt, devolution.UpdatedAt);
}
