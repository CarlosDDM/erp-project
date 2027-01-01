using Erp.Domain.Entities;

namespace Erp.Domain.Interfaces;

public interface ISystemOptionsRepository
{
    /// <summary>A linha geral e a exceção da loja, rastreadas; nulo quando a linha não existe.</summary>
    Task<(SystemOptions? General, SystemOptions? Store)> FindAsync(int? companyId, CancellationToken ct = default);

    void Add(SystemOptions options);
}
