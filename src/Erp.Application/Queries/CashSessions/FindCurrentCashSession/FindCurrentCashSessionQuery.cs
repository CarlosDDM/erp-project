using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.CashSessions.FindCurrentCashSession;

public sealed record FindCurrentCashSessionQuery(int UserId) : IRequest<Result<CashSessionResponse>>;
