using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.ReadModels;

namespace Erp.Domain.Interfaces;

public interface ISalesChannelRepository
{
    void Add(SalesChannel channel);

    /// <summary>Rastreado, com o mapa de pagamentos.</summary>
    Task<SalesChannel?> FindForUpdateAsync(int id, CancellationToken ct = default);

    Task<SalesChannel?> FindByPublicIdAsync(string publicId, CancellationToken ct = default);
    Task<bool> NameExistsAsync(string name, int? ignoreId, CancellationToken ct = default);
    Task<List<ChannelDetail>> ListAsync(CancellationToken ct = default);

    /// <summary>Produtos com o preço e o saldo da loja; com <paramref name="since"/>, inclui os excluídos.</summary>
    Task<PagedResult<ChannelProduct>> ListProductsAsync(Company company, int pageNumber, int pageSize, DateTime? since,
        CancellationToken ct = default);
}
