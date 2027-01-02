using Erp.Domain.Entities;
using Erp.Domain.ReadModels;

namespace Erp.Domain.Interfaces;

public interface IPricingRepository
{
    /// <summary>Produtos não excluídos em ordem alfabética, inclusive os sem custo ou sem preço na loja.</summary>
    Task<List<ProductPricing>> ListAsync(Company company, int? productId = null, string? search = null,
        IReadOnlyCollection<int>? categoryIds = null, CancellationToken ct = default);
}
