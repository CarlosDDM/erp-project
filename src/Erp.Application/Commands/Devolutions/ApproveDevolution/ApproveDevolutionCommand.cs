using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Devolutions.ApproveDevolution;

public sealed record ApproveDevolutionCommand(int Id, int UserId, List<int>? ItemIds = null)
    : IRequest<Result<DevolutionResponse>>;
