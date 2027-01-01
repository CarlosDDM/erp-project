using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Requests;

public sealed record OpenCashSessionRequest(int CompanyId, int UserId, decimal OpeningAmount);

/// <summary>Suprimento ou sangria, sempre em dinheiro.</summary>
/// <remarks>
/// ExpectedMovements é opcional: quantas movimentações o caixa tinha. Se não bater, o lançamento é recusado,
/// para uma gravação repetida depois de uma demora não mexer no dinheiro duas vezes.
/// </remarks>
public sealed record CashMovementRequest(int UserId, decimal Amount, string Reason, int? ExpectedMovements = null,
    int? CompanyId = null);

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
