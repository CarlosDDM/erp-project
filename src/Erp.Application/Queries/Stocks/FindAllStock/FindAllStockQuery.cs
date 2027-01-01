using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Stocks.FindAllStock;

public sealed record FindAllStockQuery() : PagedRequest, IRequest<Result<PaginationResponse<StockResponse>>>
{
    public int? CompanyId { get; init; }
    public int? ProductId { get; init; }
    public string? Search { get; init; }
    public bool OnlyAvailable { get; init; }
    public bool OnlyOutOfStock { get; init; }
}
