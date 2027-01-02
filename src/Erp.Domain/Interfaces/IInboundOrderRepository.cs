using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Inputs;
using Erp.Domain.ReadModels;

namespace Erp.Domain.Interfaces;

public interface IInboundOrderRepository
{
    void Add(InboundOrder order);

    /// <summary>Rastreado, com itens e problemas.</summary>
    Task<InboundOrder?> FindForUpdateAsync(int id, CancellationToken ct = default);

    Task<InboundOrder?> FindByNumberForUpdateAsync(int channelId, string externalNumber, CancellationToken ct = default);

    /// <summary>Os que estão na fila e já podem ser processados, dos mais antigos para os novos.</summary>
    Task<List<int>> ListDueAsync(DateTime now, int take, CancellationToken ct = default);

    Task<int?> FindSaleIdAsync(int inboundOrderId, CancellationToken ct = default);
    Task<PagedResult<InboundSummary>> ListAsync(int pageNumber, int pageSize, InboundFilter filter, CancellationToken ct = default);
    Task<InboundDetail?> FindDetailAsync(int id, CancellationToken ct = default);
    Task<int?> FindIdByNumberAsync(int channelId, string externalNumber, CancellationToken ct = default);
    Task<string?> FindPayloadAsync(int id, CancellationToken ct = default);

    /// <summary>Esquece o que foi carregado, para tentar de novo depois de uma gravação recusada.</summary>
    void Reset();
}
