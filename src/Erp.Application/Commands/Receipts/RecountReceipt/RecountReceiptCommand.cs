using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Receipts.RecountReceipt;

public sealed record RecountReceiptCommand(int Id, int UserId, uint Version) : IRequest<Result<ReceiptResponse>>;
