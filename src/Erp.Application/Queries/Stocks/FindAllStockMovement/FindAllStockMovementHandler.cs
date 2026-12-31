using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Stocks.FindAllStockMovement;

public sealed class FindAllStockMovementHandler
    : IRequestHandler<FindAllStockMovementQuery, Result<PaginationResponse<StockMovementResponse>>>
{
    private readonly IStockRepository _repository;
    private readonly ILogger<FindAllStockMovementHandler> _logger;

    public FindAllStockMovementHandler(IStockRepository repository, ILogger<FindAllStockMovementHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<PaginationResponse<StockMovementResponse>>> Handle(FindAllStockMovementQuery query, CancellationToken ct)
    {
        _logger.LogInformation("Listando movimentações de estoque. Página: {PageNumber}, Tamanho da página: {PageSize}",
            query.Page, query.PageSize);

        // O Npgsql só aceita DateTime em UTC para timestamptz.
        var result = await _repository.ListMovementsAsync(
            query.Page, query.PageSize, query.CompanyId, query.ProductId, query.Type,
            query.From?.UtcDateTime, query.To?.UtcDateTime, ct);

        var items = result.Items.Select(StockMovementResponse.From).ToList();

        return Result<PaginationResponse<StockMovementResponse>>.Ok(
            new PaginationResponse<StockMovementResponse>(items, result.Page, result.PageSize, result.TotalCount));
    }
}
