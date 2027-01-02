using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Receipts.ResolveDifference;

public sealed record ResolveDifferenceCommand(int Id, ResolveDifferenceRequest Data) : IRequest<Result<ReceiptResponse>>;
