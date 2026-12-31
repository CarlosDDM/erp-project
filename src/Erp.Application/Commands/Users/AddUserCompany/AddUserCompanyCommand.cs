using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Users.AddUserCompany;

public sealed record AddUserCompanyCommand(int UserId, int CompanyId, int RoleId) : IRequest<Result<UserResponse>>;
