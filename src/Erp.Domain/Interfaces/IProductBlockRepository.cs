using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.ReadModels;

namespace Erp.Domain.Interfaces;

public interface IProductBlockRepository
{
    /// <summary>Bloqueios de um tipo, de todas as lojas, rastreados; gravar com IUnitOfWork.</summary>
    Task<List<ProductBlock>> FindForUpdateAsync(int productId, ProductBlockType type, CancellationToken ct = default);

    /// <summary>
    /// Quais destes produtos estão bloqueados na loja, pelo bloqueio dela ou pelo de todas, em uma consulta só.
    /// </summary>
    Task<List<BlockedProduct>> FindBlockedAsync(ProductBlockType type, int companyId, IReadOnlyCollection<int> productIds,
        CancellationToken ct = default);

    void Add(ProductBlock block);
    void Remove(ProductBlock block);
}
