using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Application.Services;

/// <summary>Consulta em memória da classificação: níveis acima de um item, descendentes e markup herdado.</summary>
public sealed class CategoryIndex
{
    private readonly Dictionary<int, Category> _byId;
    private readonly ILookup<int?, Category> _byParent;

    public CategoryIndex(IReadOnlyCollection<Category> categories)
    {
        _byId = categories.ToDictionary(c => c.Id);
        _byParent = categories.ToLookup(c => c.ParentCategoryId);
    }

    public bool Contains(int id) => _byId.ContainsKey(id);

    /// <summary>O nível pedido a partir de um item; nulo quando o produto foi classificado acima dele.</summary>
    public Category? FindLevel(int? categoryId, CategoryLevel level)
        => PathToRoot(categoryId).FirstOrDefault(c => c.Level == level);

    public IReadOnlyCollection<int> WithDescendants(int id)
        => [id, .. _byParent[id].SelectMany(c => WithDescendants(c.Id))];

    /// <summary>O item mais específico que define um markup.</summary>
    public Category? FindMarkupSource(int? categoryId)
        => PathToRoot(categoryId).FirstOrDefault(c => c.MarkupPercent is not null);

    private IEnumerable<Category> PathToRoot(int? categoryId)
    {
        while (categoryId is int id && _byId.TryGetValue(id, out var category))
        {
            yield return category;
            categoryId = category.ParentCategoryId;
        }
    }
}
