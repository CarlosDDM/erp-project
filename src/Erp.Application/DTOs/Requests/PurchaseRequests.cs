namespace Erp.Application.DTOs.Requests;

public sealed record FindAllPurchaseRequest : PagedRequest
{
    public int? CompanyId { get; init; }
    public int? SupplierId { get; init; }
    public int? ProductId { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }

    /// <summary>Só as compras antigas, que não vieram de uma nota.</summary>
    public bool WithoutReceipt { get; init; }
}
