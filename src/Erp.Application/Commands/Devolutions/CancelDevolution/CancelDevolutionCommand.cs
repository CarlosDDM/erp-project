using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Devolutions.CancelDevolution;

public sealed record CancelDevolutionCommand(int Id, List<int>? ItemIds = null) : IRequest<Result<DevolutionResponse>>;
