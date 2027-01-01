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
    public bool IsDisabled { get; private set; }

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
        var normalizedLogin = ValidateProfile(name, login);

        if (normalizedLogin.IsFailure)
            return Result<User>.Fail(normalizedLogin.Error);

        var password = ValidateHashedPassword(hashedPassword);

        if (password.IsFailure)
            return Result<User>.Fail(password.Error);

        return Result<User>.Ok(new User(name, normalizedLogin.Value!, hashedPassword));
    }

    public Result Update(string name, string login)
    {
        var normalizedLogin = ValidateProfile(name, login);

        if (normalizedLogin.IsFailure)
            return Result.Fail(normalizedLogin.Error);

        this.Name = name;
        this.Login = normalizedLogin.Value!;
        this.UpdatedAt = DateTime.UtcNow;
        return Result.Ok();
    }

    public Result ChangePassword(string hashedPassword)
    {
        var password = ValidateHashedPassword(hashedPassword);

        if (password.IsFailure)
            return password;

        this.HashedPassword = hashedPassword;
        this.UpdatedAt = DateTime.UtcNow;
        return Result.Ok();
    }

    public Result Disable()
    {
        if (this.IsDisabled)
            return Result.Fail("O usuário já está inativo.");

        this.IsDisabled = true;
        this.UpdatedAt = DateTime.UtcNow;
        return Result.Ok();
    }

    public Result Enable()
    {
        if (!this.IsDisabled)
            return Result.Fail("O usuário já está ativo.");

        this.IsDisabled = false;
        this.UpdatedAt = DateTime.UtcNow;
        return Result.Ok();
    }

    public Result AddCompany(int companyId, int roleId)
    {
        if (_userCompanies.Any(uc => uc.CompanyId == companyId))
            return Result.Fail("Usuário já vinculado a esta empresa.", ErrorType.Conflict);

        var userCompany = UserCompany.CreateForUser(this.Id, companyId, roleId);

        if (userCompany.IsFailure)
            return Result.Fail(userCompany.Error);

        _userCompanies.Add(userCompany.Value!);
        this.UpdatedAt = DateTime.UtcNow;
        return Result.Ok();
    }

    public Result ChangeRole(int companyId, int roleId)
    {
        var userCompany = _userCompanies.FirstOrDefault(uc => uc.CompanyId == companyId);

        if (userCompany is null)
            return Result.Fail("Usuário não está vinculado a esta empresa.", ErrorType.NotFound);

        var changed = userCompany.ChangeRole(roleId);

        if (changed.IsSuccess)
            this.UpdatedAt = DateTime.UtcNow;

        return changed;
    }

    public Result RemoveCompany(int companyId)
    {
        var userCompany = _userCompanies.FirstOrDefault(uc => uc.CompanyId == companyId);

        if (userCompany is null)
            return Result.Fail("Usuário não está vinculado a esta empresa.", ErrorType.NotFound);

        if (_userCompanies.Count == 1)
            return Result.Fail("O usuário deve estar vinculado a pelo menos uma empresa.");

        _userCompanies.Remove(userCompany);
        this.UpdatedAt = DateTime.UtcNow;
        return Result.Ok();
    }

    /// <summary>Valida nome e login e devolve o login normalizado.</summary>
    private static Result<string> ValidateProfile(string name, string login)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 60)
            return Result<string>.Fail("O nome deve ter entre 1 e 60 caracteres.");

        var normalizedLogin = login?.Trim().ToLowerInvariant();

        if (string.IsNullOrEmpty(normalizedLogin) || normalizedLogin.Length > 60)
            return Result<string>.Fail("O login deve ter entre 1 e 60 caracteres.");

        if (normalizedLogin.Any(char.IsWhiteSpace))
            return Result<string>.Fail("O login não pode conter espaços.");

        return Result<string>.Ok(normalizedLogin);
    }

    private static Result ValidateHashedPassword(string hashedPassword)
    {
        if (string.IsNullOrWhiteSpace(hashedPassword) || hashedPassword.Length > 255)
            return Result.Fail("A senha é obrigatória e não pode ter mais de 255 caracteres.");

        return Result.Ok();
    }
}
