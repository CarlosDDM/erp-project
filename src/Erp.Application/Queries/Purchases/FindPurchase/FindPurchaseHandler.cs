using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Purchases.FindPurchase;

public sealed class FindPurchaseHandler : IRequestHandler<FindPurchaseQuery, Result<PurchaseResponse>>
{
    private readonly ISupplierPurchasingRepository _repository;
    private readonly ILogger<FindPurchaseHandler> _logger;

    public FindPurchaseHandler(ISupplierPurchasingRepository repository, ILogger<FindPurchaseHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<PurchaseResponse>> Handle(FindPurchaseQuery query, CancellationToken ct)
    {
        _logger.LogInformation("Buscando compra {PurchasingId}", query.Id);

        var purchase = await _repository.FindDetailAsync(query.Id, ct);

        if (purchase is null)
        {
            _logger.LogWarning("Compra {PurchasingId} não encontrada", query.Id);
            return Result<PurchaseResponse>.Fail("Compra não encontrada.", ErrorType.NotFound);
        }

        return Result<PurchaseResponse>.Ok(PurchaseResponse.From(purchase));
    }
}
