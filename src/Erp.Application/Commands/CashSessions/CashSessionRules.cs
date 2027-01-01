using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.CashSessions;

internal static class CashSessionRules
{
    public static Result CashSessionNotFound(int id) => Result.Fail($"Caixa {id} não encontrado.", ErrorType.NotFound);

    /// <summary>Caixa aberto do usuário na empresa da operação, rastreado e com as movimentações.</summary>
    public static async Task<Result<CashSession>> FindOpenInCompanyAsync(
        this ICashSessionRepository repository, int userId, int companyId, CancellationToken ct)
    {
        var session = await repository.FindOpenForUpdateAsync(userId, ct);

        return session is null || session.CompanyId != companyId
            ? Result<CashSession>.Fail($"O usuário {userId} não possui caixa aberto na empresa {companyId}.",
                ErrorType.Conflict)
            : Result<CashSession>.Ok(session);
    }

    /// <summary>Relê o caixa já gravado, com nomes de empresa e usuários.</summary>
    public static async Task<Result<CashSessionResponse>> ReadResponseAsync(
        this ICashSessionRepository repository, int sessionId, CancellationToken ct)
    {
        var detail = await repository.FindDetailAsync(sessionId, ct);

        return detail is null
            ? Result<CashSessionResponse>.Fail($"Caixa {sessionId} não encontrado.", ErrorType.NotFound)
            : Result<CashSessionResponse>.Ok(CashSessionResponse.From(detail));
    }
}
