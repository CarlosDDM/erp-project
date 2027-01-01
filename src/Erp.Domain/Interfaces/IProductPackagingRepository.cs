using Erp.Domain.Entities;

namespace Erp.Domain.Interfaces;

public interface IProductPackagingRepository
{
    /// <summary>Rastreada, sem preços; gravar com IUnitOfWork.</summary>
    Task<ProductPackaging?> FindForUpdateAsync(int productId, int id, CancellationToken ct = default);
    void Add(ProductPackaging packaging);
    void Add(PackagingPrice price);
    void Remove(ProductPackaging packaging);

    /// <summary>Alguma venda a tem: ela não pode ser apagada, só desativada.</summary>
    Task<bool> IsUsedAsync(int id, CancellationToken ct = default);
}
