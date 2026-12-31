using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Users.ChangeUserCompanyRole;

public sealed record ChangeUserCompanyRoleCommand(int UserId, int CompanyId, int RoleId) : IRequest<Result<UserResponse>>;
