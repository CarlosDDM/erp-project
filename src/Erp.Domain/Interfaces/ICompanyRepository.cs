using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Domain.Interfaces;

public interface ICompanyRepository
{
    Task<Company> AddAsync(Company company, CancellationToken ct = default);
    Task<Company?> FirstOrDefaultAsync(int id, CancellationToken ct = default);
    Task<PagedResult<Company>> ListAllAsync(int pageNumber, int pageSize, CompanyType? type = null, int? parentCompanyId = null, bool includeDisabled = false, CancellationToken ct = default);
    void Add(Company company);
    Task<Company?> FindForUpdateAsync(int id, CancellationToken ct = default);
    Task<bool> CnpjExistsAsync(string cnpj, int? ignoreCompanyId = null, CancellationToken ct = default);
    Task<bool> HasBranchesAsync(int companyId, CancellationToken ct = default);
    Task<bool> HasActiveBranchesAsync(int companyId, CancellationToken ct = default);
    Task<Company> UpdateAsync(Company company, CancellationToken ct = default);
    Task<bool> SoftDeleteAsync(Company company, CancellationToken ct = default);
}
