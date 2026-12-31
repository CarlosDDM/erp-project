using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Users.ChangeUserPassword;

public sealed record ChangeUserPasswordCommand(int Id, string NewPassword) : IRequest<Result>
{
    // A senha não pode vazar por logs.
    public override string ToString() => $"{nameof(ChangeUserPasswordCommand)} {{ Id = {Id} }}";
}
