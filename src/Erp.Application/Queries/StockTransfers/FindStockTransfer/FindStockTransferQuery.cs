using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.StockTransfers.FindStockTransfer;

public sealed record FindStockTransferQuery(int Id) : IRequest<Result<StockTransferResponse>>;
