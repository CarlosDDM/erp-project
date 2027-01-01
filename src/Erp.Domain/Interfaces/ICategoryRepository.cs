using Erp.Domain.Entities;

namespace Erp.Domain.Interfaces;

public interface ICategoryRepository
{
    void Add(Category category);
    void Remove(Category category);
    Task<Category?> FirstOrDefaultAsync(int id, CancellationToken ct = default);
    Task<Category?> FindForUpdateAsync(int id, CancellationToken ct = default);

    /// <summary>Compara sem diferenciar maiúsculas, apenas entre os que têm o mesmo pai.</summary>
    Task<bool> NameExistsAsync(string name, int? parentCategoryId, int? ignoreCategoryId = null, CancellationToken ct = default);

    /// <summary>Verdadeiro se há subníveis ou produtos ligados, inclusive produtos excluídos.</summary>
    Task<bool> IsInUseAsync(int id, CancellationToken ct = default);

    /// <summary>Todos os níveis, em ordem alfabética.</summary>
    Task<List<Category>> ListAllAsync(CancellationToken ct = default);
}
