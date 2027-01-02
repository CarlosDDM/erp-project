using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Purchases.FindAllPurchase;

public sealed class FindAllPurchaseHandler
    : IRequestHandler<FindAllPurchaseQuery, Result<PaginationResponse<PurchaseResponse>>>
{
    private readonly ISupplierPurchasingRepository _repository;
    private readonly ILogger<FindAllPurchaseHandler> _logger;

    public FindAllPurchaseHandler(ISupplierPurchasingRepository repository, ILogger<FindAllPurchaseHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<PaginationResponse<PurchaseResponse>>> Handle(FindAllPurchaseQuery query, CancellationToken ct)
    {
        _logger.LogInformation("Listando compras. Página: {PageNumber}, Tamanho da página: {PageSize}",
            query.Page, query.PageSize);

        // O Npgsql só aceita DateTime em UTC para timestamptz.
        var result = await _repository.ListAllAsync(
            query.Page, query.PageSize, query.CompanyId, query.SupplierId, query.ProductId,
            query.From?.UtcDateTime, query.To?.UtcDateTime, ct,
            query.WithoutReceipt);

        var items = result.Items.Select(PurchaseResponse.From).ToList();

        return Result<PaginationResponse<PurchaseResponse>>.Ok(
            new PaginationResponse<PurchaseResponse>(items, result.Page, result.PageSize, result.TotalCount));
    }
}
