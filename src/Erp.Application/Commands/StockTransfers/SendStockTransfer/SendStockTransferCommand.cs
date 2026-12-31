using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.StockTransfers.SendStockTransfer;

public sealed record SendStockTransferCommand(int Id, int UserId) : IRequest<Result>;
