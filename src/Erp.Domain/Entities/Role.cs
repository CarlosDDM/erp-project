using Erp.Domain.Common;

namespace Erp.Domain.Entities;

public sealed class Role
{
    public int Id { get; private set; }
    public string Type { get; private set; } = string.Empty;

    private readonly List<UserCompany> _userCompanies = [];

    public IReadOnlyCollection<UserCompany> UserCompanies => _userCompanies.AsReadOnly();

    private Role() { }

    public static Result<Role> Create(string type)
    {
        var role = new Role();
        var applied = role.Update(type);

        return applied.IsFailure ? Result<Role>.Fail(applied.Error) : Result<Role>.Ok(role);
    }

    public Result Update(string type)
    {
        var trimmed = type?.Trim();

        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > 30)
            return Result.Fail("O nome do perfil deve ter entre 1 e 30 caracteres.");

        this.Type = trimmed;
        return Result.Ok();
    }
}
