using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Receipts.CancelReceipt;

public sealed record CancelReceiptCommand(int Id, int UserId, string Reason) : IRequest<Result<ReceiptResponse>>;
