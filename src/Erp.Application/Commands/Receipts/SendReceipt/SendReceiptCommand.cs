using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Receipts.SendReceipt;

public sealed record SendReceiptCommand(int Id, int UserId, uint Version) : IRequest<Result<ReceiptResponse>>;
