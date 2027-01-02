using Microsoft.EntityFrameworkCore;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;
using Erp.Domain.ValueObjects;
using Erp.Infra.Data.Context;
using Erp.Infra.Data.Helpers;

namespace Erp.Infra.Data.Repositories;

public sealed class StockRepository : IStockRepository
{
    private const string LikeEscape = "\\";

    private readonly ErpDbContext _context;

    public StockRepository(ErpDbContext context)
    {
        _context = context;
    }

    public async Task<List<Stock>> FindForUpdateAsync(IReadOnlyCollection<StockKey> keys, CancellationToken ct = default)
    {
        var missing = keys.ToHashSet();

        var found = _context.Stocks.Local
            .Where(s => missing.Remove(new StockKey(s.CompanyId, s.ProductId)))
            .ToList();

        if (missing.Count == 0)
            return found;

        var companyIds = missing.Select(k => k.CompanyId).Distinct().ToList();
        var productIds = missing.Select(k => k.ProductId).Distinct().ToList();

        var loaded = await _context.Stocks
            .Where(s => companyIds.Contains(s.CompanyId) && productIds.Contains(s.ProductId))
            .OrderBy(s => s.ProductId)
            .ThenBy(s => s.CompanyId)
            .ToListAsync(ct);

        // O filtro por duas listas pode trazer combinações que não foram pedidas.
        found.AddRange(loaded.Where(s => missing.Contains(new StockKey(s.CompanyId, s.ProductId))));

        return found;
    }

    public Task<Dictionary<int, decimal>> QuantitiesAsync(int companyId, IReadOnlyCollection<int> productIds, CancellationToken ct = default)
        => _context.Stocks.AsNoTracking()
            .Where(s => s.CompanyId == companyId && productIds.Contains(s.ProductId))
            .ToDictionaryAsync(s => s.ProductId, s => s.Quantity, ct);

    public void Add(Stock stock)
    {
        _context.Stocks.Add(stock);
    }

    public void Add(StockMovement movement)
    {
        _context.StockMovements.Add(movement);
    }

    public async Task<string?> FindProductNameAsync(int productId, CancellationToken ct = default)
    {
        return await _context.Products
            .IgnoreQueryFilters()
            .Where(p => p.Id == productId)
            .Select(p => p.Name)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<PagedResult<StockBalance>> ListBalancesAsync(int pageNumber, int pageSize, int? companyId = null, int? productId = null,
        string? search = null, bool onlyAvailable = false, bool onlyOutOfStock = false, CancellationToken ct = default)
    {
        var stocks = _context.Stocks.AsNoTracking();

        if (companyId is not null)
            stocks = stocks.Where(s => s.CompanyId == companyId);

        if (productId is not null)
            stocks = stocks.Where(s => s.ProductId == productId);

        if (onlyAvailable)
            stocks = stocks.Where(s => s.Quantity > 0);

        if (onlyOutOfStock)
            stocks = stocks.Where(s => s.Quantity == 0);

        // O filtro global deixa os produtos excluídos fora do saldo.
        var products = _context.Products.AsNoTracking();

        if (search is not null)
        {
            var pattern = ContainsPattern(search);
            products = products.Where(p => EF.Functions.ILike(p.Name, pattern, LikeEscape)
                || (p.Barcode != null && EF.Functions.ILike(p.Barcode, pattern, LikeEscape))
                || p.Packagings.Any(k => k.IsActive && k.Barcode != null && EF.Functions.ILike(k.Barcode, pattern, LikeEscape)));
        }

        var query =
            from stock in stocks
            join product in products on stock.ProductId equals product.Id
            join company in _context.Companies on stock.CompanyId equals company.Id
            orderby product.Name, product.Id, company.Name, company.Id
            select new StockBalance(stock.Id, company.Id, company.Name, product.Id, product.Name, product.Barcode,
                stock.Quantity, stock.CreatedAt, stock.UpdatedAt);

        return await PaginationHelper.CreatePaginationResponseAsync(query, pageNumber, pageSize, ct);
    }

    public async Task<PagedResult<StockMovementDetail>> ListMovementsAsync(int pageNumber, int pageSize, int? companyId = null, int? productId = null,
        StockMovementType? type = null, DateTime? from = null, DateTime? to = null, CancellationToken ct = default)
    {
        var movements = _context.StockMovements.AsNoTracking();

        if (companyId is not null)
            movements = movements.Where(m => m.CompanyId == companyId);

        if (productId is not null)
            movements = movements.Where(m => m.ProductId == productId);

        if (type is not null)
            movements = movements.Where(m => m.Type == type);

        if (from is not null)
            movements = movements.Where(m => m.CreatedAt >= from);

        if (to is not null)
            movements = movements.Where(m => m.CreatedAt <= to);

        // O histórico precisa mostrar também produtos excluídos.
        var query =
            from movement in movements
            join product in _context.Products.IgnoreQueryFilters() on movement.ProductId equals product.Id
            join company in _context.Companies on movement.CompanyId equals company.Id
            join user in _context.Users on movement.UserId equals user.Id
            orderby movement.CreatedAt descending, movement.Id descending
            select new StockMovementDetail(movement.Id, company.Id, company.Name, product.Id, product.Name, user.Id, user.Name,
                movement.Type, movement.Quantity, movement.OrderId, movement.DevolutionId, movement.TransferId,
                movement.PurchasingId, movement.Reason, movement.CreatedAt);

        return await PaginationHelper.CreatePaginationResponseAsync(query, pageNumber, pageSize, ct);
    }

    // A barra é escapada primeiro para não duplicar os escapes de % e _.
    private static string ContainsPattern(string term) =>
        "%" + term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
}
