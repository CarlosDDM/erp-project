using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Roles;

internal static class RoleRules
{
    public static async Task<Result> ValidateTypeAvailableAsync(
        this IRoleRepository repository, string type, int? ignoreRoleId, CancellationToken ct)
    {
        if (await repository.TypeExistsAsync(type, ignoreRoleId, ct))
            return Result.Fail("Já existe um perfil com este nome.", ErrorType.Conflict);

        return Result.Ok();
    }
}
