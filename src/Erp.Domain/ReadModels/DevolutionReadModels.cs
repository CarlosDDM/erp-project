using Erp.Domain.Enums;

namespace Erp.Domain.ReadModels;

/// <summary>RefundTotal soma apenas os itens aprovados.</summary>
public sealed record DevolutionSummary(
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
    bool HasPendingItems = false)
{
    /// <summary>Canal da venda devolvida; nulo é venda do PDV.</summary>
    public string? ChannelName { get; init; }
}

public sealed record DevolutionItemDetail(
    int Id,
    int OrderItemId,
    int ProductId,
    string ProductName,
    string? Barcode,
    decimal Quantity,
    bool ReturnToStock,
    decimal RefundAmount,
    DevolutionItemStatus Status,
    DateTime CreatedAt,
    string? PackagingName = null,
    int PackageUnits = 1);

public sealed record DevolutionDetail(DevolutionSummary Devolution, IReadOnlyList<DevolutionItemDetail> Items);
