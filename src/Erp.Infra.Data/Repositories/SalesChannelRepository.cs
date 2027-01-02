using Microsoft.EntityFrameworkCore;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;
using Erp.Infra.Data.Context;
using Erp.Infra.Data.Helpers;

namespace Erp.Infra.Data.Repositories;

public sealed class SalesChannelRepository : ISalesChannelRepository
{
    private readonly ErpDbContext _context;

    public SalesChannelRepository(ErpDbContext context)
    {
        _context = context;
    }

    public void Add(SalesChannel channel) => _context.SalesChannels.Add(channel);

    public Task<SalesChannel?> FindForUpdateAsync(int id, CancellationToken ct = default)
        => _context.SalesChannels.Include(c => c.Payments).FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<SalesChannel?> FindByPublicIdAsync(string publicId, CancellationToken ct = default)
        => _context.SalesChannels.AsNoTracking().Include(c => c.Payments)
            .FirstOrDefaultAsync(c => c.PublicId == publicId, ct);

    public Task<bool> NameExistsAsync(string name, int? ignoreId, CancellationToken ct = default)
        => _context.SalesChannels.AnyAsync(c => c.Name.ToLower() == name.ToLower() && c.Id != ignoreId, ct);

    public async Task<List<ChannelDetail>> ListAsync(CancellationToken ct = default)
    {
        var channels = await (
            from channel in _context.SalesChannels.AsNoTracking()
            join company in _context.Companies on channel.CompanyId equals company.Id
            join user in _context.Users on channel.UserId equals user.Id
            orderby channel.Name, channel.Id
            select new ChannelDetail(channel.Id, channel.Name, channel.Type, company.Id, company.Name, user.Id, user.Name,
                channel.IsDisabled, channel.PublicId, channel.ApiKeyHint, channel.ProtectedWebhookSecret, channel.CreatedAt))
            .ToListAsync(ct);

        var payments = (await _context.Set<ChannelPayment>().AsNoTracking().OrderBy(p => p.ExternalCode).ToListAsync(ct))
            .ToLookup(p => p.ChannelId);

        return channels
            .Select(c => c with { Payments = payments[c.Id].Select(p => new ChannelPaymentDetail(p.ExternalCode, p.Method)).ToList() })
            .ToList();
    }

    public async Task<PagedResult<ChannelProduct>> ListProductsAsync(Company company, int pageNumber, int pageSize,
        DateTime? since, CancellationToken ct = default)
    {
        var companyId = company.Id;
        var parentId = company.ParentCompanyId;

        // Quem pede só os alterados precisa saber também dos excluídos.
        var products = since is null
            ? _context.Products.AsNoTracking()
            : _context.Products.AsNoTracking().IgnoreQueryFilters().Where(p =>
                p.CreatedAt >= since || p.UpdatedAt >= since || p.DeletedAt >= since
                || _context.SellingPrices.Any(s => s.ProductId == p.Id && s.CreatedAt >= since
                    && (s.CompanyId == null || s.CompanyId == companyId || (parentId != null && s.CompanyId == parentId)))
                || _context.Stocks.Any(s => s.ProductId == p.Id && s.CompanyId == companyId
                    && (s.CreatedAt >= since || s.UpdatedAt >= since))
                || _context.ProductBlocks.Any(b => b.ProductId == p.Id && b.CreatedAt >= since
                    && (b.CompanyId == null || b.CompanyId == companyId)));

        var page = await PaginationHelper.CreatePaginationResponseAsync(products.OrderBy(p => p.Id).Select(p => new
        {
            p.Id,
            p.Name,
            p.Brand,
            p.Barcode,
            p.Type,
            p.IsDeleted,
            p.SaleMultiple,
            p.CreatedAt,
            p.UpdatedAt,
            Price = _context.SellingPrices
                .Where(s => s.ProductId == p.Id
                    && (s.CompanyId == null || s.CompanyId == companyId || (parentId != null && s.CompanyId == parentId)))
                .OrderByDescending(s => s.CreatedAt)
                .ThenByDescending(s => s.Id)
                .Select(s => new { s.Price, s.CreatedAt })
                .FirstOrDefault(),
            Stock = _context.Stocks
                .Where(s => s.ProductId == p.Id && s.CompanyId == companyId)
                .Select(s => new { s.Quantity, s.CreatedAt, s.UpdatedAt })
                .FirstOrDefault(),
            Blocked = _context.ProductBlocks.Any(b => b.ProductId == p.Id && b.Type == ProductBlockType.Sale
                && (b.CompanyId == null || b.CompanyId == companyId))
        }), pageNumber, pageSize, ct);

        var ids = page.Items.Select(p => p.Id).ToList();

        // Uma consulta para a página inteira. Mudar uma embalagem marca o produto, e o updatedSince a enxerga.
        var packagings = (await _context.ProductPackagings.AsNoTracking()
                .Where(k => ids.Contains(k.ProductId) && k.IsActive)
                .Include(k => k.Prices
                    .Where(s => s.CompanyId == null || s.CompanyId == companyId || (parentId != null && s.CompanyId == parentId))
                    .OrderByDescending(s => s.CreatedAt)
                    .ThenByDescending(s => s.Id)
                    .Take(1))
                .OrderBy(k => k.Units)
                .ToListAsync(ct))
            .ToLookup(k => k.ProductId);

        var items = page.Items
            .Select(p => new ChannelProduct(p.Id, p.Name, p.Brand, p.Barcode, p.Type, p.Price?.Price, p.Stock?.Quantity ?? 0,
                p.Blocked, p.IsDeleted,
                new[] { p.CreatedAt, p.UpdatedAt ?? p.CreatedAt, p.Price?.CreatedAt ?? p.CreatedAt,
                    p.Stock?.UpdatedAt ?? p.Stock?.CreatedAt ?? p.CreatedAt }.Max(),
                p.SaleMultiple,
                packagings[p.Id]
                    .Select(k => new ChannelPackaging(k.Name, k.Units, k.Barcode,
                        k.PriceFor(p.Price?.Price, companyId, parentId)))
                    .ToList()))
            .ToList();

        return new PagedResult<ChannelProduct>(items, page.Page, page.PageSize, page.TotalCount);
    }
}
