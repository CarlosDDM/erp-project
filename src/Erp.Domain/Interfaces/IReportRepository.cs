using Erp.Domain.Inputs;
using Erp.Domain.ReadModels;

namespace Erp.Domain.Interfaces;

public interface IReportRepository
{
    /// <summary>Vendas pagas somadas pela dimensão; timeZoneId é o fuso IANA que define a virada do dia.</summary>
    Task<List<SalesAggregate>> SumSalesAsync(SalesDimension dimension, SalesFilter filter, string timeZoneId,
        CancellationToken ct = default);

    /// <summary>Considera também produtos excluídos que ainda têm saldo.</summary>
    Task<List<StockPosition>> ListStockPositionsAsync(int? companyId = null, IReadOnlyCollection<int>? categoryIds = null,
        CancellationToken ct = default);
}
