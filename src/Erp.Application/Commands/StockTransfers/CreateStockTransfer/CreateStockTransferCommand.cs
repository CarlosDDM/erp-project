using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.StockTransfers.CreateStockTransfer;

public sealed record CreateStockTransferCommand(
    int FromCompanyId,
    int ToCompanyId,
    int UserId,
    List<StockTransferItemRequest> Items) : IRequest<Result<StockTransferResponse>>;
