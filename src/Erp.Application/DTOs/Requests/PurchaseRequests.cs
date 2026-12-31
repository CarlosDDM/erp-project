namespace Erp.Application.DTOs.Requests;

public sealed record PurchaseItemRequest(int ProductId, decimal Quantity, decimal UnitPrice);

public sealed record CreatePurchaseRequest(
    int CompanyId,
    int SupplierId,
    int UserId,
    List<PurchaseItemRequest> Items);

public sealed record FindAllPurchaseRequest : PagedRequest
{
    public int? CompanyId { get; init; }
    public int? SupplierId { get; init; }
    public int? ProductId { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
}
