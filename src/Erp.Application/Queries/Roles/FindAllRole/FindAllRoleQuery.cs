using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Roles.FindAllRole;

public sealed record FindAllRoleQuery : IRequest<Result<List<RoleResponse>>>;
