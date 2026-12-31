using Erp.Domain.Entities;

namespace Erp.Domain.Interfaces;

public interface IRoleRepository
{
    void Add(Role role);
    Task<Role?> FirstOrDefaultAsync(int id, CancellationToken ct = default);
    Task<Role?> FindForUpdateAsync(int id, CancellationToken ct = default);

    /// <summary>Compara sem diferenciar maiúsculas de minúsculas.</summary>
    Task<bool> TypeExistsAsync(string type, int? ignoreRoleId = null, CancellationToken ct = default);

    Task<List<Role>> ListAllAsync(CancellationToken ct = default);
}
