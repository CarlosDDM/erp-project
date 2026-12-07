using Erp.Domain.Common;
using Erp.Domain.Entities;

namespace Erp.Domain.Interfaces;

public interface ICompanyRepository
{
    Task<Company> AddAsync(Company company, CancellationToken ct = default);
    Task<Company?> FirstOrDefaultAsync(int id, CancellationToken ct = default);
    Task<PagedResult<Company>> ListAllAsync(int pageNumber, int pageSize, CancellationToken ct = default);
    Task<Company> UpdateAsync(Company company, CancellationToken ct = default);
    Task<bool> SoftDeleteAsync(Company company, CancellationToken ct = default);
}
