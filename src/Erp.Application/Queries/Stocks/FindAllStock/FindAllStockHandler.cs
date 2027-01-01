using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Stocks.FindAllStock;

public sealed class FindAllStockHandler : IRequestHandler<FindAllStockQuery, Result<PaginationResponse<StockResponse>>>
{
    private readonly IStockRepository _repository;
    private readonly ILogger<FindAllStockHandler> _logger;

    public FindAllStockHandler(IStockRepository repository, ILogger<FindAllStockHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<PaginationResponse<StockResponse>>> Handle(FindAllStockQuery query, CancellationToken ct)
    {
        _logger.LogInformation("Listando estoque. Página: {PageNumber}, Tamanho da página: {PageSize}", query.Page, query.PageSize);

        var search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();

        var result = await _repository.ListBalancesAsync(
            query.Page, query.PageSize, query.CompanyId, query.ProductId, search, query.OnlyAvailable, query.OnlyOutOfStock, ct);

        var items = result.Items.Select(StockResponse.From).ToList();

        return Result<PaginationResponse<StockResponse>>.Ok(
            new PaginationResponse<StockResponse>(items, result.Page, result.PageSize, result.TotalCount));
    }
}
