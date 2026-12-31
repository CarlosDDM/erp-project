using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Devolutions.CreateDevolution;

public sealed record CreateDevolutionCommand(
    int OrderId,
    int CompanyId,
    int UserId,
    string? Reason,
    List<DevolutionItemRequest> Items) : IRequest<Result<DevolutionResponse>>;
