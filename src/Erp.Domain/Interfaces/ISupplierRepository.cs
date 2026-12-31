using Erp.Domain.Common;
using Erp.Domain.Entities;

namespace Erp.Domain.Interfaces;

public interface ISupplierRepository
{
    void Add(Supplier supplier);
    Task<Supplier?> FirstOrDefaultAsync(int id, CancellationToken ct = default);
    Task<Supplier?> FindForUpdateAsync(int id, CancellationToken ct = default);
    Task<bool> CnpjExistsAsync(string cnpj, int? ignoreSupplierId = null, CancellationToken ct = default);

    /// <summary>Filtra por nome (<paramref name="search"/>) ou CNPJ (<paramref name="cnpjSearch"/>), sem diferenciar maiúsculas.</summary>
    Task<PagedResult<Supplier>> ListAllAsync(int pageNumber, int pageSize, string? search = null, string? cnpjSearch = null, bool includeDisabled = false, CancellationToken ct = default);
}
