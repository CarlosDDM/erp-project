using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.ReadModels;

namespace Erp.Domain.Interfaces;

/// <summary>A devolução é criada pelo pedido; aqui só há consulta.</summary>
public interface IDevolutionRepository
{
    /// <summary>Devolve a devolução rastreada, com os itens.</summary>
    Task<Devolution?> FindForUpdateAsync(int id, CancellationToken ct = default);

    /// <summary>Produto de cada item de pedido informado.</summary>
    Task<Dictionary<int, int>> FindProductIdsAsync(IReadOnlyCollection<int> orderItemIds, CancellationToken ct = default);

    /// <summary>Considera também produtos excluídos.</summary>
    Task<DevolutionDetail?> FindDetailAsync(int id, CancellationToken ct = default);

    /// <summary>Da mais recente para a mais antiga; as datas devem estar em UTC.</summary>
    Task<PagedResult<DevolutionSummary>> ListAllAsync(int pageNumber, int pageSize, int? orderId = null,
        int? companyId = null, DateTime? from = null, DateTime? to = null, bool onlyPending = false,
        CancellationToken ct = default);

    /// <summary>Diz se a venda veio de um canal, sem passar por caixa.</summary>
    Task<bool> IsChannelSaleAsync(int orderId, CancellationToken ct = default);
}
