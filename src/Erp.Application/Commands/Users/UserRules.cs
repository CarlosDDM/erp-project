using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Users;

internal static class UserRules
{
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;

    public static Result ValidatePassword(string? password)
    {
        if (password is null || password.Length is < PasswordMinLength or > PasswordMaxLength)
            return Result.Fail($"A senha deve ter entre {PasswordMinLength} e {PasswordMaxLength} caracteres.");

        return Result.Ok();
    }

    public static async Task<Result> ValidateLoginAvailableAsync(
        this IUserRepository repository, string login, int? ignoreUserId, CancellationToken ct)
    {
        if (await repository.LoginExistsAsync(login, ignoreUserId, ct))
            return Result.Fail("Já existe um usuário com este login.", ErrorType.Conflict);

        return Result.Ok();
    }

    public static async Task<Result> ValidateCompanyAsync(this ICompanyRepository repository, int companyId, CancellationToken ct)
    {
        var company = await repository.FirstOrDefaultAsync(companyId, ct);

        if (company is null)
            return Result.Fail($"Empresa {companyId} não encontrada.", ErrorType.NotFound);

        if (company.IsDisabled)
            return Result.Fail($"A empresa {companyId} está desabilitada.");

        return Result.Ok();
    }

    public static async Task<Result> ValidateActiveUserAsync(this IUserRepository repository, int userId, CancellationToken ct)
    {
        var user = await repository.FirstOrDefaultAsync(userId, ct);

        if (user is null)
            return Result.Fail($"Usuário {userId} não encontrado.", ErrorType.NotFound);

        if (user.IsDisabled)
            return Result.Fail($"O usuário {userId} está desabilitado.");

        return Result.Ok();
    }

    public static async Task<Result> ValidateRoleAsync(this IRoleRepository repository, int roleId, CancellationToken ct)
    {
        if (await repository.FirstOrDefaultAsync(roleId, ct) is null)
            return Result.Fail($"Perfil {roleId} não encontrado.", ErrorType.NotFound);

        return Result.Ok();
    }
}
