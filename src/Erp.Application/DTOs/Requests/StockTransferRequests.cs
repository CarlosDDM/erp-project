using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Requests;

public sealed record StockTransferItemRequest(int ProductId, decimal Quantity);

public sealed record CreateStockTransferRequest(
    int FromCompanyId,
    int ToCompanyId,
    int UserId,
    List<StockTransferItemRequest> Items);

public sealed record StockTransferActionRequest(int UserId);

public sealed record FindAllStockTransferRequest : PagedRequest
{
    public int? CompanyId { get; init; }
    public StockTransferStatus? Status { get; init; }
}
