using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.CashSessions.WithdrawCashSession;

public sealed record WithdrawCashSessionCommand(int CashSessionId, int UserId, decimal Amount, string Reason,
    int? ExpectedMovements = null)
    : IRequest<Result<CashSessionResponse>>;
