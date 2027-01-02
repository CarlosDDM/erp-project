using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Counting.RegisterRead;

public sealed record RegisterReadCommand(int ReceiptId, CountingReadRequest Data) : IRequest<Result<CountingReadResponse>>;
