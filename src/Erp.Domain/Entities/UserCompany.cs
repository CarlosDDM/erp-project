using Erp.Domain.Common;

namespace Erp.Domain.Entities;

public sealed class UserCompany
{
    public int UserId { get; private set; }
    public int CompanyId { get; private set; }
    public int RoleId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private UserCompany() { }

    private UserCompany(int userId, int companyId, int roleId)
    {
        this.UserId = userId;
        this.CompanyId = companyId;
        this.RoleId = roleId;
        this.CreatedAt = DateTime.UtcNow;
    }

    public static Result<UserCompany> Create(int userId, int companyId, int roleId)
    {
        if (userId <= 0)
            return Result<UserCompany>.Fail("O Id do usuário é obrigatório e não pode ser negativo.");

        var validation = ValidateLink(companyId, roleId);

        if (validation.IsFailure)
            return Result<UserCompany>.Fail(validation.Error);

        return Result<UserCompany>.Ok(new UserCompany(userId, companyId, roleId));
    }

    // Usado pelo User, que pode ainda não ter Id: o EF preenche o UserId ao salvar.
    internal static Result<UserCompany> CreateForUser(int userId, int companyId, int roleId)
    {
        var validation = ValidateLink(companyId, roleId);

        if (validation.IsFailure)
            return Result<UserCompany>.Fail(validation.Error);

        return Result<UserCompany>.Ok(new UserCompany(userId, companyId, roleId));
    }

    internal Result ChangeRole(int roleId)
    {
        var validation = ValidateLink(this.CompanyId, roleId);

        if (validation.IsSuccess)
            this.RoleId = roleId;

        return validation;
    }

    private static Result ValidateLink(int companyId, int roleId)
    {
        if (companyId <= 0)
            return Result.Fail("O Id da empresa é obrigatório e não pode ser negativo.");

        if (roleId <= 0)
            return Result.Fail("O Id do perfil é obrigatório e não pode ser negativo.");

        return Result.Ok();
    }
}
