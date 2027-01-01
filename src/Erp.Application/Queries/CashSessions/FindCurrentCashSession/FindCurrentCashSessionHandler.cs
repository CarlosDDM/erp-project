using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.CashSessions.FindCurrentCashSession;

public sealed class FindCurrentCashSessionHandler
    : IRequestHandler<FindCurrentCashSessionQuery, Result<CashSessionResponse>>
{
    private readonly ICashSessionRepository _repository;
    private readonly ILogger<FindCurrentCashSessionHandler> _logger;

    public FindCurrentCashSessionHandler(ICashSessionRepository repository,
        ILogger<FindCurrentCashSessionHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<CashSessionResponse>> Handle(FindCurrentCashSessionQuery query, CancellationToken ct)
    {
        _logger.LogInformation("Buscando o caixa aberto do usuário {UserId}", query.UserId);

        var id = await _repository.FindOpenIdAsync(query.UserId, ct);
        var detail = id is null ? null : await _repository.FindDetailAsync(id.Value, ct);

        if (detail is null)
        {
            _logger.LogWarning("Usuário {UserId} sem caixa aberto", query.UserId);
            return Result<CashSessionResponse>.Fail($"O usuário {query.UserId} não possui caixa aberto.",
                ErrorType.NotFound);
        }

        return Result<CashSessionResponse>.Ok(CashSessionResponse.From(detail));
    }
}
