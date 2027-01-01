using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Requests;

/// <summary>ReturnToStock falso para mercadoria avariada.</summary>
public sealed record DevolutionItemRequest(int OrderItemId, decimal Quantity, bool ReturnToStock = true);

/// <summary>CompanyId é a loja que recebe a mercadoria, que pode não ser a da venda.</summary>
public sealed record CreateDevolutionRequest(
    int OrderId,
    int CompanyId,
    int UserId,
    string? Reason,
    List<DevolutionItemRequest> Items);

/// <summary>
/// Sem ItemIds, vale para todos os itens pendentes. RefundMethod é obrigatório quando há valor a reembolsar.
/// </summary>
public sealed record ApproveDevolutionRequest(int UserId, List<int>? ItemIds = null,
    OrderPaymentMethod? RefundMethod = null);

public sealed record CancelDevolutionRequest(List<int>? ItemIds = null);

public sealed record FindAllDevolutionRequest : PagedRequest
{
    public int? OrderId { get; init; }
    public int? CompanyId { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
    public bool OnlyPending { get; init; }
}
