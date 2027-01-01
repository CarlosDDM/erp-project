using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Responses;

public sealed record CategoryResponse(
    int Id,
    string Name,
    CategoryLevel Level,
    int? ParentId,
    DateTime CreatedAt,
    DateTime? UpdatedAt
)
{
    public static CategoryResponse From(Category category) => new(
        category.Id,
        category.Name,
        category.Level,
        category.ParentId,
        category.CreatedAt,
        category.UpdatedAt);
}

public sealed record CategoryTreeResponse(
    int Id,
    string Name,
    CategoryLevel Level,
    List<CategoryTreeResponse> Children
)
{
    public static List<CategoryTreeResponse> Build(IEnumerable<Category> categories)
    {
        var byParent = categories.ToLookup(c => c.ParentId);

        List<CategoryTreeResponse> Children(int? parentId) => byParent[parentId]
            .Select(c => new CategoryTreeResponse(c.Id, c.Name, c.Level, Children(c.Id)))
            .ToList();

        return Children(null);
    }
}
