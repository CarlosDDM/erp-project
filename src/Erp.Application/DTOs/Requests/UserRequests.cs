namespace Erp.Application.DTOs.Requests;

public sealed record UserCompanyRequest(int CompanyId, int RoleId);

public sealed record CreateUserRequest(string Name, string Login, string Password, List<UserCompanyRequest> Companies)
{
    // A senha não pode vazar por logs.
    public override string ToString() => $"{nameof(CreateUserRequest)} {{ Login = {Login} }}";
}

public sealed record UpdateUserRequest(string Name, string Login);

public sealed record ChangeUserPasswordRequest(string NewPassword)
{
    public override string ToString() => nameof(ChangeUserPasswordRequest);
}

public sealed record ChangeUserCompanyRoleRequest(int RoleId);
