using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;

namespace Erp.Application.Commands;

/// <summary>Único lugar que decide se um bloqueio impede uma operação. Quem permite a operação não chama.</summary>
internal static class ProductBlockRules
{
    private static string SaleBlocked(string name) => $"A venda de '{name}' está bloqueada nesta loja.";

    /// <summary>A mensagem de um produto bloqueado para venda, com o motivo.</summary>
    public static string SaleBlockedMessage(BlockedProduct block) => WithReason(SaleBlocked(block.ProductName), block.Reason);

    private static string WithReason(string message, string? reason)
        => reason is null ? message : $"{message} Motivo: {reason.TrimEnd('.')}.";

    /// <summary>Para vender na loja: criar ou aumentar um pedido e finalizá-lo.</summary>
    public static Task<Result> ValidateSaleAllowedAsync(this IProductBlockRepository repository,
        int companyId, IEnumerable<int> productIds, CancellationToken ct)
        => ValidateAsync(repository, ProductBlockType.Sale, companyId, productIds,
            SaleBlocked, ct);

    /// <summary>Para mercadoria nova na loja: compra e ajuste de entrada.</summary>
    public static Task<Result> ValidateStockEntryAllowedAsync(this IProductBlockRepository repository,
        int companyId, IEnumerable<int> productIds, CancellationToken ct)
        => ValidateAsync(repository, ProductBlockType.StockEntry, companyId, productIds,
            name => $"A entrada de '{name}' no estoque está bloqueada nesta loja.", ct);

    /// <summary>Para transferir até a loja: criar a transferência e enviá-la. Receber o que já saiu é permitido.</summary>
    public static Task<Result> ValidateTransferAllowedAsync(this IProductBlockRepository repository,
        int toCompanyId, IEnumerable<int> productIds, CancellationToken ct)
        => ValidateAsync(repository, ProductBlockType.StockEntry, toCompanyId, productIds,
            name => $"A entrada de '{name}' no estoque está bloqueada na loja de destino.", ct);

    private static async Task<Result> ValidateAsync(IProductBlockRepository repository, ProductBlockType type,
        int companyId, IEnumerable<int> productIds, Func<string, string> message, CancellationToken ct)
    {
        var blocked = await repository.FindBlockedAsync(type, companyId, productIds.Distinct().ToList(), ct);

        if (blocked.Count == 0)
            return Result.Ok();

        // Todos de uma vez, para a pessoa não descobrir um bloqueio por tentativa.
        var messages = blocked.Select(b => WithReason(message(b.ProductName), b.Reason));

        return Result.Fail(string.Join(' ', messages), ErrorType.Conflict);
    }
}
