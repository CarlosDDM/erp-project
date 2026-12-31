using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Users.UpdateUser;

public sealed record UpdateUserCommand(int Id, string Name, string Login) : IRequest<Result<UserResponse>>;
