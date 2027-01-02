using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Receipts.CompleteReceipt;

public sealed record CompleteReceiptCommand(int Id, int UserId, uint Version) : IRequest<Result<ReceiptResponse>>;
