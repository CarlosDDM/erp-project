using Erp.Domain.Common;
using Erp.Domain.Entities;

namespace Erp.Domain.Interfaces;

public interface ISupplierPurchasingRepository
{
    void Add(SupplierPurchasing purchasing);

    /// <summary>Considera também produtos excluídos.</summary>
    Task<PurchaseDetail?> FindDetailAsync(int id, CancellationToken ct = default);

    /// <summary>Em ordem de Id; considera também produtos excluídos.</summary>
    Task<List<PurchaseDetail>> ListDetailsByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);

    /// <summary>Da mais recente para a mais antiga; as datas devem estar em UTC.</summary>
    Task<PagedResult<PurchaseDetail>> ListAllAsync(int pageNumber, int pageSize, int? companyId = null, int? supplierId = null,
        int? productId = null, DateTime? from = null, DateTime? to = null, CancellationToken ct = default);
}
