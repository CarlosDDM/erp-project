using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Users.RemoveUserCompany;

public sealed record RemoveUserCompanyCommand(int Id, int CompanyId) : IRequest<Result>;
