using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Users.DisableUser;

public sealed record DisableUserCommand(int Id) : IRequest<Result>;
