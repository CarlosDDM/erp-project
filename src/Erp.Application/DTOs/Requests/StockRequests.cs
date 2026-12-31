using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Requests;

public sealed record AdjustStockRequest(int CompanyId, int ProductId, int UserId, decimal Quantity, string Reason);

public sealed record FindAllStockRequest : PagedRequest
{
    public int? CompanyId { get; init; }
    public int? ProductId { get; init; }
    public string? Search { get; init; }
    public bool OnlyAvailable { get; init; }
}

public sealed record FindAllStockMovementRequest : PagedRequest
{
    public int? CompanyId { get; init; }
    public int? ProductId { get; init; }
    public StockMovementType? Type { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
}
