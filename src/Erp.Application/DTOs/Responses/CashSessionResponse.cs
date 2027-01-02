using Erp.Domain.Enums;
using Erp.Domain.ReadModels;

namespace Erp.Application.DTOs.Responses;

public sealed record CashMovementResponse(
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

/// <summary>
/// Difference positiva é sobra e negativa é falta; nula sem os dois valores. Sem contagem, Expected é o total
/// recebido na forma de pagamento.
/// </summary>
public sealed record CashClosingResponse(OrderPaymentMethod Method, decimal? Expected, decimal? Counted,
    decimal? Difference);

/// <summary>
/// Com o caixa aberto não há conferência nem totais esperados (Closings vazio e TotalDifference nulo),
/// para a contagem ser cega. OpeningKnown falso: ninguém informou o dinheiro da gaveta na abertura.
/// </summary>
public sealed record CashSessionResponse(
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
    List<CashMovementResponse> Movements,
    List<CashClosingResponse> Closings,
    decimal? TotalDifference,
    bool OpeningKnown,
    bool CountsOnClose)
{
    public static CashSessionResponse From(CashSessionDetail detail)
    {
        var session = detail.Session;
        var closed = session.Status == CashSessionStatus.Closed;

        var movements = detail.Movements
            .Select(m => new CashMovementResponse(m.Id, m.UserId, m.UserName, m.Type, m.PaymentMethod, m.Amount,
                m.OrderId, m.DevolutionId, m.Reason, m.CreatedAt))
            .ToList();

        var closings = (closed ? detail.Closings : [])
            .Select(c => new CashClosingResponse(c.PaymentMethod, c.Expected, c.Counted, c.Counted - c.Expected))
            .ToList();

        return new CashSessionResponse(session.Id, session.CompanyId, session.CompanyName, session.UserId,
            session.UserName, session.OpeningAmount, session.Status, session.OpenedAt, session.UpdatedAt,
            session.ClosedAt, session.ClosedByUserId, session.ClosedByUserName, session.ClosingNote, movements,
            closings, closed && closings.Any(c => c.Difference is not null) ? closings.Sum(c => c.Difference) : null,
            session.OpeningKnown, session.CountsOnClose);
    }
}

public sealed record CashSessionSummaryResponse(
    int Id,
    int CompanyId,
    string CompanyName,
    int UserId,
    string UserName,
    decimal OpeningAmount,
    CashSessionStatus Status,
    DateTime OpenedAt,
    DateTime? ClosedAt,
    int? ClosedByUserId,
    string? ClosedByUserName,
    decimal? TotalDifference,
    bool OpeningKnown,
    bool CountsOnClose)
{
    public static CashSessionSummaryResponse From(CashSessionSummary session) => new(session.Id, session.CompanyId,
        session.CompanyName, session.UserId, session.UserName, session.OpeningAmount, session.Status, session.OpenedAt,
        session.ClosedAt, session.ClosedByUserId, session.ClosedByUserName, session.TotalDifference,
        session.OpeningKnown, session.CountsOnClose);
}
