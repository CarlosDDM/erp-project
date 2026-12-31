using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.StockTransfers.FindStockTransfer;

public sealed class FindStockTransferHandler : IRequestHandler<FindStockTransferQuery, Result<StockTransferResponse>>
{
    private readonly IStockTransferRepository _repository;
    private readonly ILogger<FindStockTransferHandler> _logger;

    public FindStockTransferHandler(IStockTransferRepository repository, ILogger<FindStockTransferHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<StockTransferResponse>> Handle(FindStockTransferQuery query, CancellationToken ct)
    {
        _logger.LogInformation("Buscando transferência {TransferId}", query.Id);

        var detail = await _repository.FindDetailAsync(query.Id, ct);

        if (detail is null)
        {
            _logger.LogWarning("Transferência {TransferId} não encontrada", query.Id);
            return Result<StockTransferResponse>.Fail($"Transferência {query.Id} não encontrada.", ErrorType.NotFound);
        }

        return Result<StockTransferResponse>.Ok(StockTransferResponse.From(detail));
    }
}
