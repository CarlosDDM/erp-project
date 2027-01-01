namespace Erp.Application.DTOs.Requests;

/// <summary>
/// Desconto, frete e impostos são da linha inteira. AddedTaxes: IPI e ICMS-ST. RecoverableTaxes: créditos de ICMS, PIS e COFINS.
/// </summary>
public sealed record PurchaseItemRequest(
    int ProductId,
    decimal Quantity,
    decimal UnitPrice,
    decimal Discount = 0,
    decimal Freight = 0,
    decimal AddedTaxes = 0,
    decimal RecoverableTaxes = 0);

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
