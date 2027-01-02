using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Requests;

/// <summary>Quantidade e preço são os da embalagem em que veio; sem embalagem, são por unidade.</summary>
public sealed record ReceiptItemRequest(int ProductId, decimal Quantity, decimal UnitPrice, int? PackagingId = null,
    string? Note = null);

/// <summary>
/// A nota inteira. Ao criar, <c>ClientId</c> é gerado pela tela e o mesmo envio repetido não cria outra; ao
/// alterar, <c>Version</c> é a que a tela leu.
/// </summary>
public sealed record SaveReceiptRequest(
    Guid ClientId,
    int CompanyId,
    int SupplierId,
    int UserId,
    string? Number,
    string? Series,
    DateOnly? IssuedOn,
    DateOnly? ArrivedOn,
    string? Note,
    decimal Freight,
    decimal Discount,
    decimal AddedTaxes,
    decimal RecoverableTaxes,
    List<ReceiptItemRequest> Items,
    uint? Version = null);

public sealed record ReceiptActionRequest(int UserId, uint Version);

public sealed record ReceiptReasonRequest(int UserId, string Reason);

/// <summary>O que fazer com uma diferença. O item é o produto ou, se não identificado, o código.</summary>
public sealed record ResolveDifferenceRequest(
    int UserId,
    uint Version,
    ReceiptDecisionAction Action,
    int? ProductId = null,
    string? Code = null,
    string? Reason = null,
    decimal? UnitCost = null,
    int? LinkedProductId = null);

public sealed record FindAllReceiptRequest : PagedRequest
{
    public int? CompanyId { get; init; }
    public int? SupplierId { get; init; }
    public GoodsReceiptStatus? Status { get; init; }
}
