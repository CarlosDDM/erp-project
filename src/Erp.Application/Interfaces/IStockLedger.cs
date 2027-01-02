using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Rules;
using Erp.Domain.ValueObjects;

namespace Erp.Application.Interfaces;

/// <summary>
/// Uma alteração de saldo. Informe o documento pela instância quando ele é gravado na mesma
/// operação (ainda sem Id), ou pelo Id quando já existe.
/// </summary>
public sealed record StockChange(int CompanyId, int ProductId, int UserId, StockMovementType Type, decimal Quantity)
{
    public Order? Order { get; init; }
    public Devolution? Devolution { get; init; }
    public SupplierPurchasing? Purchasing { get; init; }
    public int? OrderId { get; init; }
    public int? DevolutionId { get; init; }
    public int? TransferId { get; init; }
    public string? Reason { get; init; }

    /// <summary>Custo unitário de uma entrada; nulo mantém o custo médio da loja.</summary>
    public StockCost? Cost { get; init; }

    /// <summary>Numa saída de estorno, tira da média o custo que a entrada pôs.</summary>
    public CostReversal? Reversal { get; init; }

    /// <summary>Quando a mercadoria entrou na rede; nulo usa o momento atual.</summary>
    public DateTime? AcquiredAt { get; init; }
}

/// <summary>
/// Único ponto que altera saldos e registra o histórico. Não grava: quem chama decide quando
/// chamar IUnitOfWork.SaveChangesAsync, e não deve gravar se houver falha.
/// </summary>
public interface IStockLedger
{
    /// <summary>Devolve o saldo já atualizado.</summary>
    Task<Result<Stock>> ApplyAsync(StockChange change, CancellationToken ct = default);

    /// <summary>Carrega todos os saldos de uma vez e aplica em ordem crescente de produto.</summary>
    Task<Result> ApplyAsync(IReadOnlyCollection<StockChange> changes, CancellationToken ct = default);

    /// <summary>Saldos com o custo médio. Depois de ApplyAsync reaproveita os já carregados, sem nova consulta.</summary>
    Task<IReadOnlyList<Stock>> FindStocksAsync(int companyId, IEnumerable<int> productIds, CancellationToken ct = default);
}
