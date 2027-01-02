using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.ReadModels;

namespace Erp.Domain.Interfaces;

public interface IGoodsReceiptRepository
{
    void Add(GoodsReceipt receipt);
    void Add(GoodsReceiptRead read);

    /// <summary>Rastreada, com itens, decisões, histórico e o que entrou; gravar com IUnitOfWork.</summary>
    Task<GoodsReceipt?> FindForUpdateAsync(int id, CancellationToken ct = default);

    Task<int?> FindIdByClientIdAsync(Guid clientId, CancellationToken ct = default);

    /// <summary>Versão da linha no banco, para conferir se a tela está desatualizada.</summary>
    uint VersionOf(GoodsReceipt receipt);

    /// <summary>Há outra nota viva do fornecedor com o mesmo número e série.</summary>
    Task<bool> NumberExistsAsync(int supplierId, string number, string series, int? ignoreId, CancellationToken ct = default);

    Task<PagedResult<ReceiptSummary>> ListAsync(int pageNumber, int pageSize, int? companyId, int? supplierId,
        GoodsReceiptStatus? status, CancellationToken ct = default);

    Task<List<CountingSummary>> ListAwaitingCountAsync(int companyId, CancellationToken ct = default);

    /// <summary>De todas as contagens da nota.</summary>
    Task<List<GoodsReceiptRead>> ListReadsAsync(int receiptId, CancellationToken ct = default);

    Task<GoodsReceiptRead?> FindReadAsync(Guid id, CancellationToken ct = default);

    /// <summary>Entrou mais do produto na loja depois deste momento (compra, ajuste ou transferência).</summary>
    Task<List<int>> ProductsWithEntryAfterAsync(int companyId, IReadOnlyCollection<int> productIds, DateTime after,
        CancellationToken ct = default);

    /// <summary>
    /// Executa com a nota travada: leituras e o fim da contagem da mesma nota passam uma de cada vez. Só o que
    /// terminar sem falha fica gravado.
    /// </summary>
    Task<T> WithLockAsync<T>(int receiptId, Func<Task<T>> action, CancellationToken ct = default) where T : Result;
}
