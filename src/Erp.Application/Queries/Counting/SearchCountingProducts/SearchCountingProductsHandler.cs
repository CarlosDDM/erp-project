using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Counting.SearchCountingProducts;

public sealed class SearchCountingProductsHandler(IProductRepository products)
    : IRequestHandler<SearchCountingProductsQuery, Result<List<CountingProductResponse>>>
{
    private const int MaxResults = 12;

    public async Task<Result<List<CountingProductResponse>>> Handle(SearchCountingProductsQuery query,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query.Search))
            return Result<List<CountingProductResponse>>.Ok([]);

        var page = await products.SearchAsync(1, MaxResults, null, query.Search, null, ct: ct);

        return Result<List<CountingProductResponse>>.Ok(page.Items
            .Select(p => new CountingProductResponse(p.Id, p.Name, p.Brand, p.Barcode, p.Type, p.Packagings
                .Where(k => k.IsActive)
                .Select(k => new CountingPackagingResponse(k.Id, k.Name, k.Units))
                .ToList()))
            .ToList());
    }
}
