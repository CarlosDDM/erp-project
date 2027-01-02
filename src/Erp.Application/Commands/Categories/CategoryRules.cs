using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Categories;

internal static class CategoryRules
{
    public static Result NotFound(int id) => Result.Fail($"Categoria {id} não encontrada.", ErrorType.NotFound);

    /// <summary>Sem Id devolve sucesso com valor nulo.</summary>
    public static async Task<Result<Category?>> FindOptionalAsync(this ICategoryRepository repository, int? id,
        CancellationToken ct)
    {
        if (id is not int categoryId)
            return Result<Category?>.Ok(null);

        var category = await repository.FirstOrDefaultAsync(categoryId, ct);

        return category is null
            ? Result<Category?>.Fail(NotFound(categoryId).Error, ErrorType.NotFound)
            : Result<Category?>.Ok(category);
    }

    public static async Task<Result> ValidateNameAvailableAsync(this ICategoryRepository repository, string name,
        int? parentCategoryId, int? ignoreCategoryId, CancellationToken ct)
        => await repository.NameExistsAsync(name, parentCategoryId, ignoreCategoryId, ct)
            ? Result.Fail("Já existe um item com este nome no mesmo nível.", ErrorType.Conflict)
            : Result.Ok();
}
