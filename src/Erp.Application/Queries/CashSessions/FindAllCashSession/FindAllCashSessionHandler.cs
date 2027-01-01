using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.CashSessions.FindAllCashSession;

public sealed class FindAllCashSessionHandler
    : IRequestHandler<FindAllCashSessionQuery, Result<PaginationResponse<CashSessionSummaryResponse>>>
{
    private readonly ICashSessionRepository _repository;
    private readonly ILogger<FindAllCashSessionHandler> _logger;

    public FindAllCashSessionHandler(ICashSessionRepository repository, ILogger<FindAllCashSessionHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<PaginationResponse<CashSessionSummaryResponse>>> Handle(FindAllCashSessionQuery query,
        CancellationToken ct)
    {
        _logger.LogInformation("Listando caixas. Página: {PageNumber}, Tamanho da página: {PageSize}",
            query.Page, query.PageSize);

        // O Npgsql só aceita DateTime em UTC para timestamptz.
        var result = await _repository.ListAllAsync(
            query.Page, query.PageSize, query.CompanyId, query.UserId, query.Status,
            query.From?.UtcDateTime, query.To?.UtcDateTime, ct);

        var items = result.Items.Select(CashSessionSummaryResponse.From).ToList();

        return Result<PaginationResponse<CashSessionSummaryResponse>>.Ok(
            new PaginationResponse<CashSessionSummaryResponse>(items, result.Page, result.PageSize, result.TotalCount));
    }
}
