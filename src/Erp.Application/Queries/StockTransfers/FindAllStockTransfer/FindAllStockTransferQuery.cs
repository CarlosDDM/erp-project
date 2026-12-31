using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.Queries.StockTransfers.FindAllStockTransfer;

public sealed record FindAllStockTransferQuery() : PagedRequest, IRequest<Result<PaginationResponse<StockTransferSummaryResponse>>>
{
    public int? CompanyId { get; init; }
    public StockTransferStatus? Status { get; init; }
}
