using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.StockTransfers.CancelStockTransfer;

public sealed record CancelStockTransferCommand(int Id) : IRequest<Result>;
