using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Domain.Interfaces;

public interface IProductRepository
{
    /// <exception cref="DuplicateRecordException">Outro produto gravou o mesmo código de barras.</exception>
    Task<Product> AddAsync(Product product, CancellationToken ct = default);
    Task<PagedResult<Product>> ListAllAsync(int pageNumber, int pageSize, CancellationToken ct = default);
    Task<PagedResult<Product>> ListAllAsync(int pageNumber, int pageSize, Company company, CancellationToken ct = default);
    /// <summary>Filtros nulos não restringem; sem empresa, o preço é o da rede.</summary>
    Task<PagedResult<Product>> SearchAsync(int pageNumber, int pageSize, Company? company, string? search,
        IReadOnlyCollection<int>? categoryIds, ProductBlockType? blocked = null, bool withoutPrice = false,
        CancellationToken ct = default);
    Task<Product?> FirstOrDefaultAsync(int id, CancellationToken ct = default);
    Task<Product?> FirstOrDefaultAsync(int id, Company company, CancellationToken ct = default);
    /// <summary>Rastreado e sem preços; gravar com IUnitOfWork.</summary>
    Task<Product?> FindForUpdateAsync(int id, CancellationToken ct = default);
    Task<Product?> FirstOrDefaultByBarcodeAsync(string barcode, CancellationToken ct = default);
    Task<Product?> FirstOrDefaultByBarcodeAsync(string barcode, Company company, CancellationToken ct = default);
    /// <summary>Produtos não excluídos, em uma única consulta, sem preços.</summary>
    Task<List<Product>> ListByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);
    /// <summary>Inclui os excluídos, para operações sobre vendas já feitas.</summary>
    Task<List<Product>> ListByIdsIncludingDeletedAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);
    /// <summary>
    /// Produtos não excluídos com qualquer um dos Ids ou códigos de barras, cada um com o preço
    /// vigente para a empresa, sem consultar produto a produto.
    /// </summary>
    Task<List<Product>> ListForSaleAsync(IReadOnlyCollection<int> ids, IReadOnlyCollection<string> barcodes,
        Company company, CancellationToken ct = default);
    Task<bool> ExistsBarcodeAsync(string barcode, CancellationToken ct = default);
    /// <exception cref="DuplicateRecordException">Outro produto gravou o mesmo código de barras.</exception>
    Task<Product> UpdateAsync(Product product, CancellationToken ct = default);
    Task<bool> SoftDeleteAsync(Product product, CancellationToken ct = default);
}
