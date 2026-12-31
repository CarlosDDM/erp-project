using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Users.EnableUser;

public sealed record EnableUserCommand(int Id) : IRequest<Result>;
