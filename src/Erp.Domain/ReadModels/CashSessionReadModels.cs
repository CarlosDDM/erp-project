using Erp.Domain.Enums;

namespace Erp.Domain.ReadModels;

public sealed record CashSessionSummary(
    int Id,
    int CompanyId,
    string CompanyName,
    int UserId,
    string UserName,
    decimal OpeningAmount,
    CashSessionStatus Status,
    DateTime OpenedAt,
    DateTime? UpdatedAt,
    DateTime? ClosedAt,
    int? ClosedByUserId,
    string? ClosedByUserName,
    string? ClosingNote,
    decimal? TotalDifference = null,
    bool OpeningKnown = true,
    bool CountsOnClose = true);

public sealed record CashMovementDetail(
    int Id,
    int UserId,
    string UserName,
    CashMovementType Type,
    OrderPaymentMethod PaymentMethod,
    decimal Amount,
    int? OrderId,
    int? DevolutionId,
    string? Reason,
    DateTime CreatedAt);

public sealed record CashClosingDetail(OrderPaymentMethod PaymentMethod, decimal? Expected, decimal? Counted);

public sealed record CashSessionDetail(
    CashSessionSummary Session,
    List<CashMovementDetail> Movements,
    List<CashClosingDetail> Closings);
