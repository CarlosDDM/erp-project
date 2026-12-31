using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.StockTransfers.FindAllStockTransfer;

public sealed class FindAllStockTransferHandler
    : IRequestHandler<FindAllStockTransferQuery, Result<PaginationResponse<StockTransferSummaryResponse>>>
{
    private readonly IStockTransferRepository _repository;
    private readonly ILogger<FindAllStockTransferHandler> _logger;

    public FindAllStockTransferHandler(IStockTransferRepository repository, ILogger<FindAllStockTransferHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<PaginationResponse<StockTransferSummaryResponse>>> Handle(FindAllStockTransferQuery query, CancellationToken ct)
    {
        _logger.LogInformation("Listando transferências. Página: {PageNumber}, Tamanho da página: {PageSize}",
            query.Page, query.PageSize);

        var result = await _repository.ListAllAsync(query.Page, query.PageSize, query.CompanyId, query.Status, ct);

        var items = result.Items.Select(StockTransferSummaryResponse.From).ToList();

        return Result<PaginationResponse<StockTransferSummaryResponse>>.Ok(
            new PaginationResponse<StockTransferSummaryResponse>(items, result.Page, result.PageSize, result.TotalCount));
    }
}
