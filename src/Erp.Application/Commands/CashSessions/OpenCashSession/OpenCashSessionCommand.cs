using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.CashSessions.OpenCashSession;

public sealed record OpenCashSessionCommand(int CompanyId, int UserId, decimal OpeningAmount)
    : IRequest<Result<CashSessionResponse>>;
