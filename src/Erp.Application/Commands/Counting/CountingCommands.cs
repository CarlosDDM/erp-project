using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Counting;

public sealed record RegisterReadCommand(int ReceiptId, CountingReadRequest Data) : IRequest<Result<CountingReadResponse>>;

public sealed record FinishCountingCommand(int ReceiptId, int Round, int UserId) : IRequest<Result>;
