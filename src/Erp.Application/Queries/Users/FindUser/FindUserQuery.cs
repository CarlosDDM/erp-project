using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Users.FindUser;

public sealed record FindUserQuery(int Id) : IRequest<Result<UserResponse>>;
