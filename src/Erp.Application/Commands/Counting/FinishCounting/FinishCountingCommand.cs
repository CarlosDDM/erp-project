using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Counting.FinishCounting;

public sealed record FinishCountingCommand(int ReceiptId, int Round, int UserId) : IRequest<Result>;
