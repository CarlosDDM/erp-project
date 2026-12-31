using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;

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
}
