using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Users.FindAllUser;

public sealed record FindAllUserQuery() : PagedRequest, IRequest<Result<PaginationResponse<UserResponse>>>
{
    public int? CompanyId { get; init; }
    public bool IncludeDisabled { get; init; }
}
