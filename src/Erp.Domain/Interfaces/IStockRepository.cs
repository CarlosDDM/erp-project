using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.ReadModels;
using Erp.Domain.ValueObjects;

namespace Erp.Domain.Interfaces;

public interface IStockRepository
{
    /// <summary>
    /// Devolve os saldos rastreados das chaves informadas. Reaproveita os que já estão no contexto
    /// (inclusive os recém-adicionados) e busca os demais em uma única consulta.
    /// </summary>
    Task<List<Stock>> FindForUpdateAsync(IReadOnlyCollection<StockKey> keys, CancellationToken ct = default);

    /// <summary>Saldo de cada produto na loja, em uma consulta; quem nunca teve movimento não vem.</summary>
    Task<Dictionary<int, decimal>> QuantitiesAsync(int companyId, IReadOnlyCollection<int> productIds, CancellationToken ct = default);

    void Add(Stock stock);
    void Add(StockMovement movement);

    /// <summary>Considera também produtos excluídos.</summary>
    Task<string?> FindProductNameAsync(int productId, CancellationToken ct = default);

    Task<PagedResult<StockBalance>> ListBalancesAsync(int pageNumber, int pageSize, int? companyId = null, int? productId = null,
        string? search = null, bool onlyAvailable = false, bool onlyOutOfStock = false, CancellationToken ct = default);

    /// <summary>Do mais recente para o mais antigo; as datas devem estar em UTC.</summary>
    Task<PagedResult<StockMovementDetail>> ListMovementsAsync(int pageNumber, int pageSize, int? companyId = null, int? productId = null,
        StockMovementType? type = null, DateTime? from = null, DateTime? to = null, CancellationToken ct = default);
}
