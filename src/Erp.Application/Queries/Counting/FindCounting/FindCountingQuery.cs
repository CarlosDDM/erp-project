using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Counting.FindCounting;

public sealed record FindCountingQuery(int ReceiptId) : IRequest<Result<CountingResponse>>;
