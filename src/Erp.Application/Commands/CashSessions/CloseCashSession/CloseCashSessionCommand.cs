using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.CashSessions.CloseCashSession;

public sealed record CloseCashSessionCommand(int CashSessionId, int UserId, List<CashCountRequest> Counted,
    string? Note = null) : IRequest<Result<CashSessionResponse>>;
