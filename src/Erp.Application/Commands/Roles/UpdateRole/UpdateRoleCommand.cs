using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Roles.UpdateRole;

public sealed record UpdateRoleCommand(int Id, string Type) : IRequest<Result<RoleResponse>>;
