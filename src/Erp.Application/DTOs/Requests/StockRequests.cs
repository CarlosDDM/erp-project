using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Requests;

/// <summary>UnitCost é opcional e só vale para entradas, como a contagem inicial do estoque.</summary>
public sealed record AdjustStockRequest(int CompanyId, int ProductId, int UserId, decimal Quantity, string Reason, decimal? UnitCost = null);

public sealed record FindAllStockRequest : PagedRequest
{
    public int? CompanyId { get; init; }
    public int? ProductId { get; init; }
    public string? Search { get; init; }
    public bool OnlyAvailable { get; init; }
    public bool OnlyOutOfStock { get; init; }
}

public sealed record FindAllStockMovementRequest : PagedRequest
{
    public int? CompanyId { get; init; }
    public int? ProductId { get; init; }
    public StockMovementType? Type { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
}
