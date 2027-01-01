using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.CashSessions.WithdrawCashSession;

/// <remarks>
/// CashSessionId zero é o caixa do operador na empresa informada em CompanyId, aberto agora se a loja não pede o
/// dinheiro da gaveta.
/// </remarks>
public sealed record WithdrawCashSessionCommand(int CashSessionId, int UserId, decimal Amount, string Reason,
    int? ExpectedMovements = null, int? CompanyId = null)
    : IRequest<Result<CashSessionResponse>>;
