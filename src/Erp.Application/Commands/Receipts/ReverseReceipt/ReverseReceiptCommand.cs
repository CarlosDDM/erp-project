using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Receipts.ReverseReceipt;

public sealed record ReverseReceiptCommand(int Id, int UserId, string Reason) : IRequest<Result<ReceiptResponse>>;
