using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.ReadModels;

namespace Erp.Domain.Interfaces;

public interface IStockTransferRepository
{
    void Add(StockTransfer transfer);

    /// <summary>Devolve a transferência rastreada, com os itens carregados.</summary>
    Task<StockTransfer?> FindForUpdateAsync(int id, CancellationToken ct = default);

    Task<StockTransferDetail?> FindDetailAsync(int id, CancellationToken ct = default);

    /// <summary>companyId filtra tanto a origem quanto o destino.</summary>
    Task<PagedResult<StockTransferSummary>> ListAllAsync(int pageNumber, int pageSize, int? companyId = null,
        StockTransferStatus? status = null, CancellationToken ct = default);
}
