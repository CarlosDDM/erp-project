using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Roles.CreateRole;

public sealed record CreateRoleCommand(string Type) : IRequest<Result<RoleResponse>>;
