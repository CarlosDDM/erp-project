using Erp.Domain.Common;

namespace Erp.Domain.Interfaces;

public interface IReportRepository
{
    /// <param name="timeZoneId">Fuso IANA que define a virada do dia.</param>
    Task<List<SalesAggregate>> SumSalesAsync(SalesDimension dimension, SalesFilter filter, string timeZoneId,
        CancellationToken ct = default);

    /// <summary>Considera também produtos excluídos que ainda têm saldo.</summary>
    Task<List<StockPosition>> ListStockPositionsAsync(int? companyId = null, IReadOnlyCollection<int>? categoryIds = null,
        CancellationToken ct = default);
}
