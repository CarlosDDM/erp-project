using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;

namespace Erp.Application.Tests.Blocks;

/// <summary>Bloqueios em memória, com o alcance por loja do domínio. O nome do produto é "Produto {id}".</summary>
internal sealed class FakeProductBlockRepository : IProductBlockRepository
{
    public List<ProductBlock> Blocks { get; } = [];

    public ProductBlock Bloquear(ProductBlockType type, int productId = 1, int? companyId = null, string? reason = null, int userId = 1)
    {
        var block = ProductBlock.Create(productId, type, companyId, reason, userId).Value!;
        Blocks.Add(block);
        return block;
    }

    public Task<List<ProductBlock>> FindForUpdateAsync(int productId, ProductBlockType type, CancellationToken ct = default)
        => Task.FromResult(Blocks.Where(b => b.ProductId == productId && b.Type == type).ToList());

    public Task<List<BlockedProduct>> FindBlockedAsync(ProductBlockType type, int companyId,
        IReadOnlyCollection<int> productIds, CancellationToken ct = default)
        => Task.FromResult(Blocks
            .Where(b => b.Type == type && b.AppliesTo(companyId) && productIds.Contains(b.ProductId))
            .GroupBy(b => b.ProductId)
            .Select(g => g.OrderBy(b => b.CompanyId is null).First())
            .Select(b => new BlockedProduct(b.ProductId, $"Produto {b.ProductId}", b.Reason))
            .ToList());

    public void Add(ProductBlock block) => Blocks.Add(block);

    public void Remove(ProductBlock block) => Blocks.Remove(block);
}
