using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using Erp.Domain.Rules;

namespace Erp.Application.Commands.CashSessions;

internal static class CashSessionRules
{
    public static Result CashSessionNotFound(int id) => Result.Fail($"Caixa {id} não encontrado.", ErrorType.NotFound);

    /// <summary>
    /// Caixa aberto do usuário na empresa da operação, rastreado e com as movimentações. Onde a loja não pede o
    /// dinheiro da gaveta, o caixa que falta é aberto aqui e gravado junto com a operação.
    /// </summary>
    public static async Task<Result<CashSession>> FindOrOpenAsync(this ICashSessionRepository repository,
        ISystemOptionsRepository options, int userId, int companyId, CancellationToken ct)
    {
        var session = await repository.FindOpenForUpdateAsync(userId, ct);

        if (session is not null)
            return session.CompanyId == companyId
                ? Result<CashSession>.Ok(session)
                : NoRegister(userId, companyId);

        var rules = await options.ReadCashRulesAsync(companyId, ct);

        if (rules.AskOpeningCash)
            return NoRegister(userId, companyId);

        var opened = CashSession.OpenAutomatically(companyId, userId, rules.CountCashOnClose);

        if (opened.IsSuccess)
            repository.Add(opened.Value!);

        return opened;
    }

    public static async Task<CashRules> ReadCashRulesAsync(this ISystemOptionsRepository options, int companyId,
        CancellationToken ct)
    {
        var (general, store) = await options.FindAsync(companyId, ct);
        return CashRules.Resolve(general, store);
    }

    private static Result<CashSession> NoRegister(int userId, int companyId) => Result<CashSession>.Fail(
        $"O usuário {userId} não possui caixa aberto na empresa {companyId}.", ErrorType.Conflict);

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
