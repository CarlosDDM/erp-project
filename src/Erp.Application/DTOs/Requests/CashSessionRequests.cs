using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Requests;

public sealed record OpenCashSessionRequest(int CompanyId, int UserId, decimal OpeningAmount);

/// <summary>Suprimento ou sangria, sempre em dinheiro.</summary>
public sealed record CashMovementRequest(int UserId, decimal Amount, string Reason);

public sealed record CashCountRequest(OrderPaymentMethod Method, decimal Amount);

public sealed record CloseCashSessionRequest(int UserId, List<CashCountRequest> Counted, string? Note = null);

public sealed record FindAllCashSessionRequest : PagedRequest
{
    public int? CompanyId { get; init; }
    public int? UserId { get; init; }
    public CashSessionStatus? Status { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
}
