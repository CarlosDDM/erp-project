using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Responses;

public sealed record CategoryResponse(
    int Id,
    string Name,
    CategoryLevel Level,
    int? ParentCategoryId,
    decimal? MarkupPercent,
    DateTime CreatedAt,
    DateTime? UpdatedAt
)
{
    public static CategoryResponse From(Category category) => new(
        category.Id,
        category.Name,
        category.Level,
        category.ParentCategoryId,
        category.MarkupPercent,
        category.CreatedAt,
        category.UpdatedAt);
}

public sealed record CategoryTreeResponse(
    int Id,
    string Name,
    CategoryLevel Level,
    decimal? MarkupPercent,
    List<CategoryTreeResponse> Children
)
{
    public static List<CategoryTreeResponse> Build(IEnumerable<Category> categories)
    {
        var byParent = categories.ToLookup(c => c.ParentCategoryId);

        List<CategoryTreeResponse> Children(int? parentCategoryId) => byParent[parentCategoryId]
            .Select(c => new CategoryTreeResponse(c.Id, c.Name, c.Level, c.MarkupPercent, Children(c.Id)))
            .ToList();

        return Children(null);
    }
}
