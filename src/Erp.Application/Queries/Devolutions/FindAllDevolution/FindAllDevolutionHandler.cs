using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Devolutions.FindAllDevolution;

public sealed class FindAllDevolutionHandler
    : IRequestHandler<FindAllDevolutionQuery, Result<PaginationResponse<DevolutionSummaryResponse>>>
{
    private readonly IDevolutionRepository _repository;
    private readonly ILogger<FindAllDevolutionHandler> _logger;

    public FindAllDevolutionHandler(IDevolutionRepository repository, ILogger<FindAllDevolutionHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<PaginationResponse<DevolutionSummaryResponse>>> Handle(FindAllDevolutionQuery query,
        CancellationToken ct)
    {
        _logger.LogInformation("Listando devoluções. Página: {PageNumber}, Tamanho da página: {PageSize}",
            query.Page, query.PageSize);

        // O Npgsql só aceita DateTime em UTC para timestamptz.
        var result = await _repository.ListAllAsync(
            query.Page, query.PageSize, query.OrderId, query.CompanyId,
            query.From?.UtcDateTime, query.To?.UtcDateTime, query.OnlyPending, ct);

        var items = result.Items.Select(DevolutionSummaryResponse.From).ToList();

        return Result<PaginationResponse<DevolutionSummaryResponse>>.Ok(
            new PaginationResponse<DevolutionSummaryResponse>(items, result.Page, result.PageSize, result.TotalCount));
    }
}
