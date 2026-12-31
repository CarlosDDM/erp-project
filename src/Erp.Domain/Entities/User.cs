using Erp.Domain.Common;

namespace Erp.Domain.Entities;

public sealed class User
{
    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Login { get; private set; } = string.Empty;
    public string HashedPassword { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private readonly List<UserCompany> _userCompanies = [];

    public IReadOnlyCollection<UserCompany> UserCompanies => _userCompanies.AsReadOnly();

    private User() { }

    private User(string name, string login, string hashedPassword)
    {
        this.Name = name;
        this.Login = login;
        this.HashedPassword = hashedPassword;
        this.CreatedAt = DateTime.UtcNow;
    }

    public static Result<User> Create(string name, string login, string hashedPassword)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 60)
            return Result<User>.Fail("O nome deve ter entre 1 e 60 caracteres.");

        var normalizedLogin = login?.Trim().ToLowerInvariant();

        if (string.IsNullOrEmpty(normalizedLogin) || normalizedLogin.Length > 60)
            return Result<User>.Fail("O login deve ter entre 1 e 60 caracteres.");

        if (normalizedLogin.Any(char.IsWhiteSpace))
            return Result<User>.Fail("O login não pode conter espaços.");

        if (string.IsNullOrWhiteSpace(hashedPassword) || hashedPassword.Length > 255)
            return Result<User>.Fail("A senha é obrigatória e não pode ter mais de 255 caracteres.");

        return Result<User>.Ok(new User(name, normalizedLogin, hashedPassword));
    }

    public Result AddCompany(int companyId, int roleId)
    {
        if (_userCompanies.Any(uc => uc.CompanyId == companyId))
            return Result.Fail("Usuário já vinculado a esta empresa.");

        var userCompany = UserCompany.CreateForUser(this.Id, companyId, roleId);

        if (userCompany.IsFailure)
            return Result.Fail(userCompany.Error);

        _userCompanies.Add(userCompany.Value!);
        this.UpdatedAt = DateTime.UtcNow;
        return Result.Ok();
    }

    public Result RemoveCompany(int companyId)
    {
        var userCompany = _userCompanies.FirstOrDefault(uc => uc.CompanyId == companyId);

        if (userCompany is null)
            return Result.Fail("Usuário não está vinculado a esta empresa.");

        if (_userCompanies.Count == 1)
            return Result.Fail("O usuário deve estar vinculado a pelo menos uma empresa.");

        _userCompanies.Remove(userCompany);
        this.UpdatedAt = DateTime.UtcNow;
        return Result.Ok();
    }
}
