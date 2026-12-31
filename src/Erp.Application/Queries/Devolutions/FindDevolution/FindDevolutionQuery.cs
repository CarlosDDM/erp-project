using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Devolutions.FindDevolution;

public sealed record FindDevolutionQuery(int Id) : IRequest<Result<DevolutionResponse>>;
