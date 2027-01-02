using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Receipts.FindReceipt;

public sealed record FindReceiptQuery(int Id) : IRequest<Result<ReceiptResponse>>;
