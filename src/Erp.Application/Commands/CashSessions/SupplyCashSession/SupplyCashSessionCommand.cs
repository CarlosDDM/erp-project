using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.CashSessions.SupplyCashSession;

public sealed record SupplyCashSessionCommand(int CashSessionId, int UserId, decimal Amount, string Reason,
    int? ExpectedMovements = null)
    : IRequest<Result<CashSessionResponse>>;
