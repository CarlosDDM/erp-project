using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Counting.FindAllCounting;

public sealed record FindAllCountingQuery(int CompanyId) : IRequest<Result<List<CountingNoteResponse>>>;
