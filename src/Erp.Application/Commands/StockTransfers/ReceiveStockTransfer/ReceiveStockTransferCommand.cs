using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.StockTransfers.ReceiveStockTransfer;

public sealed record ReceiveStockTransferCommand(int Id, int UserId) : IRequest<Result>;
