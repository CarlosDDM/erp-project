using Erp.Application.Interfaces;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using Erp.Domain.ValueObjects;

namespace Erp.Application.Services;

public sealed class StockLedger : IStockLedger
{
    private readonly IStockRepository _repository;

    public StockLedger(IStockRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<Stock>> ApplyAsync(StockChange change, CancellationToken ct = default)
    {
        var applied = await ApplyAllAsync([change], ct);

        return applied.IsFailure
            ? Result<Stock>.Fail(applied.Error, applied.ErrorType)
            : Result<Stock>.Ok(applied.Value![0]);
    }

    public async Task<Result> ApplyAsync(IReadOnlyCollection<StockChange> changes, CancellationToken ct = default)
        => await ApplyAllAsync(changes, ct);

    public async Task<IReadOnlyList<Stock>> FindStocksAsync(int companyId, IEnumerable<int> productIds, CancellationToken ct = default)
        => await _repository.FindForUpdateAsync(productIds.Select(id => new StockKey(companyId, id)).ToList(), ct);

    private async Task<Result<List<Stock>>> ApplyAllAsync(IReadOnlyCollection<StockChange> changes, CancellationToken ct)
    {
        var keys = changes.Select(c => new StockKey(c.CompanyId, c.ProductId)).Distinct().ToList();

        var stocks = (await _repository.FindForUpdateAsync(keys, ct))
            .ToDictionary(s => new StockKey(s.CompanyId, s.ProductId));

        var applied = new List<Stock>(changes.Count);

        // Ordem fixa para que operações simultâneas não se bloqueiem em ciclo.
        foreach (var change in changes.OrderBy(c => c.ProductId).ThenBy(c => c.CompanyId))
        {
            var movement = CreateMovement(change);

            if (movement.IsFailure)
                return Fail(movement);

            var key = new StockKey(change.CompanyId, change.ProductId);
            stocks.TryGetValue(key, out var stock);

            if ((stock?.Quantity ?? 0) + change.Quantity < 0)
            {
                var name = await _repository.FindProductNameAsync(change.ProductId, ct);

                return Result<List<Stock>>.Fail(
                    $"Estoque insuficiente para o produto '{name}' (Id {change.ProductId}).", ErrorType.Conflict);
            }

            var isNew = stock is null;

            if (stock is null)
            {
                var created = Stock.Create(change.CompanyId, change.ProductId, 0);

                if (created.IsFailure)
                    return Fail(created);

                stock = created.Value!;
            }

            var before = stock.Quantity;
            var result = stock.ApplyMovement(change.Quantity, change.Cost, change.AcquiredAt);

            if (result.IsFailure)
                return Fail(result);

            if (change.Reversal is { } reversal)
                stock.ReverseCost(before, reversal);

            if (isNew)
            {
                _repository.Add(stock);
                stocks.Add(key, stock);
            }

            _repository.Add(movement.Value!);
            applied.Add(stock);
        }

        return Result<List<Stock>>.Ok(applied);
    }

    private static Result<StockMovement> CreateMovement(StockChange change)
    {
        if (change.Order is not null)
            return StockMovement.CreateForOrder(change.CompanyId, change.ProductId, change.UserId, change.Type,
                change.Quantity, change.Order, change.Reason);

        if (change.Devolution is not null)
            return StockMovement.CreateForDevolution(change.CompanyId, change.ProductId, change.UserId, change.Type,
                change.Quantity, change.Devolution, change.Reason);

        if (change.Purchasing is not null)
            return StockMovement.CreateForPurchasing(change.CompanyId, change.ProductId, change.UserId, change.Type,
                change.Quantity, change.Purchasing, change.Reason);

        return StockMovement.Create(change.CompanyId, change.ProductId, change.UserId, change.Type, change.Quantity,
            change.OrderId, change.DevolutionId, change.TransferId, change.Reason);
    }

    private static Result<List<Stock>> Fail(Result result) => Result<List<Stock>>.Fail(result.Error, result.ErrorType);
}
