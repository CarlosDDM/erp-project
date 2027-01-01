using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.CashSessions.FindCashSession;

public sealed record FindCashSessionQuery(int Id) : IRequest<Result<CashSessionResponse>>;
