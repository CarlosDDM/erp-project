using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.ReadModels;

namespace Erp.Domain.Interfaces;

public interface IUserRepository
{
    void Add(User user);
    Task<User?> FirstOrDefaultAsync(int id, CancellationToken ct = default);

    /// <summary>Devolve o usuário rastreado, com os vínculos carregados.</summary>
    Task<User?> FindForUpdateAsync(int id, CancellationToken ct = default);

    /// <summary>O login deve chegar normalizado.</summary>
    Task<bool> LoginExistsAsync(string login, int? ignoreUserId = null, CancellationToken ct = default);

    Task<PagedResult<User>> ListAllAsync(int pageNumber, int pageSize, int? companyId = null, bool includeDisabled = false, CancellationToken ct = default);
    Task<List<UserCompanyLink>> ListLinksAsync(IReadOnlyCollection<int> userIds, CancellationToken ct = default);
}
