using Erp.Application.Commands.Categories;
using Erp.Application.Services;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Reports;

/// <summary>Identificação de uma linha de relatório.</summary>
internal sealed record ReportKey(int? Id, string Name);

/// <summary>Filtro e nomes de departamento, seção e categoria usados pelos relatórios.</summary>
internal sealed class ReportCategories
{
    private readonly CategoryIndex _index;

    private ReportCategories(CategoryIndex index, IReadOnlyCollection<int>? filter)
    {
        _index = index;
        this.Filter = filter;
    }

    /// <summary>O item filtrado e os níveis abaixo dele; nulo sem filtro.</summary>
    public IReadOnlyCollection<int>? Filter { get; }

    public static async Task<Result<ReportCategories>> LoadAsync(ICategoryRepository repository, int? categoryId, CancellationToken ct)
    {
        var index = new CategoryIndex(await repository.ListAllAsync(ct));

        if (categoryId is not int id)
            return Result<ReportCategories>.Ok(new ReportCategories(index, null));

        return index.Contains(id)
            ? Result<ReportCategories>.Ok(new ReportCategories(index, index.WithDescendants(id)))
            : Result<ReportCategories>.Fail(CategoryRules.NotFound(id).Error, ErrorType.NotFound);
    }

    /// <summary>O nome traz o caminho, porque seções iguais podem existir em departamentos diferentes.</summary>
    public ReportKey KeyFor(int? categoryId, CategoryLevel level)
    {
        if (_index.FindLevel(categoryId, level) is not Category category)
        {
            return new ReportKey(null, level switch
            {
                CategoryLevel.Department => "Sem departamento",
                CategoryLevel.Section => "Sem seção",
                _ => "Sem categoria"
            });
        }

        var path = Enumerable.Range(1, (int)level).Select(l => _index.FindLevel(categoryId, (CategoryLevel)l)!.Name);

        return new ReportKey(category.Id, string.Join(" > ", path));
    }
}
