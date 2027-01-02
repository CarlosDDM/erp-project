using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.ReadModels;

namespace Erp.Domain.Interfaces;

public interface ICashSessionRepository
{
    void Add(CashSession session);

    /// <summary>Devolve a sessão rastreada, com as movimentações.</summary>
    Task<CashSession?> FindForUpdateAsync(int id, CancellationToken ct = default);

    /// <summary>Sessão aberta do usuário, rastreada e com as movimentações.</summary>
    Task<CashSession?> FindOpenForUpdateAsync(int userId, CancellationToken ct = default);

    Task<int?> FindOpenIdAsync(int userId, CancellationToken ct = default);

    /// <summary>
    /// Total líquido por forma de pagamento das vendas finalizadas na sessão, inclusive as canceladas depois.
    /// Considera apenas o que já está gravado.
    /// </summary>
    Task<Dictionary<OrderPaymentMethod, decimal>> SumSalesAsync(int sessionId, CancellationToken ct = default);

    Task<CashSessionDetail?> FindDetailAsync(int id, CancellationToken ct = default);

    /// <summary>Da mais recente para a mais antiga; as datas devem estar em UTC.</summary>
    Task<PagedResult<CashSessionSummary>> ListAllAsync(int pageNumber, int pageSize, int? companyId = null,
        int? userId = null, CashSessionStatus? status = null, DateTime? from = null, DateTime? to = null,
        CancellationToken ct = default);
}
