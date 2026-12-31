using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Users.CreateUser;

public sealed record CreateUserCommand(
    string Name,
    string Login,
    string Password,
    List<UserCompanyRequest> Companies) : IRequest<Result<UserResponse>>
{
    // A senha não pode vazar por logs.
    public override string ToString() => $"{nameof(CreateUserCommand)} {{ Login = {Login} }}";
}
