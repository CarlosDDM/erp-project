using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.CashSessions.FindCashSession;

public sealed class FindCashSessionHandler : IRequestHandler<FindCashSessionQuery, Result<CashSessionResponse>>
{
    private readonly ICashSessionRepository _repository;
    private readonly ILogger<FindCashSessionHandler> _logger;

    public FindCashSessionHandler(ICashSessionRepository repository, ILogger<FindCashSessionHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<CashSessionResponse>> Handle(FindCashSessionQuery query, CancellationToken ct)
    {
        _logger.LogInformation("Buscando o caixa {CashSessionId}", query.Id);

        var detail = await _repository.FindDetailAsync(query.Id, ct);

        if (detail is null)
        {
            _logger.LogWarning("Caixa {CashSessionId} não encontrado", query.Id);
            return Result<CashSessionResponse>.Fail($"Caixa {query.Id} não encontrado.", ErrorType.NotFound);
        }

        return Result<CashSessionResponse>.Ok(CashSessionResponse.From(detail));
    }
}
