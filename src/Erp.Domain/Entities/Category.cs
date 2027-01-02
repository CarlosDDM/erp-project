using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Rules;

namespace Erp.Domain.Entities;

/// <summary>
/// Um nó da classificação Departamento → Seção → Categoria. O nível vem do pai e nunca muda,
/// o que impede ciclos.
/// </summary>
public sealed class Category
{
    public const int NameMaxLength = 80;

    public int Id { get; private set; }
    public int? ParentCategoryId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public CategoryLevel Level { get; private set; }

    /// <summary>Markup padrão, em %, dos produtos deste item e dos níveis abaixo que não definirem outro.</summary>
    public decimal? MarkupPercent { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private Category() { }

    /// <summary>Sem pai é um departamento; abaixo dele vem a seção e, por fim, a categoria.</summary>
    public static Result<Category> Create(string name, Category? parent = null, decimal? markupPercent = null)
    {
        var valid = Validate(name, markupPercent);

        if (valid.IsFailure)
            return Result<Category>.Fail(valid.Error);

        if (parent?.Level == CategoryLevel.Category)
            return Result<Category>.Fail("Uma categoria não pode ter subníveis.");

        return Result<Category>.Ok(new Category
        {
            Name = name.Trim(),
            ParentCategoryId = parent?.Id,
            Level = parent is null ? CategoryLevel.Department : parent.Level + 1,
            MarkupPercent = markupPercent,
            CreatedAt = DateTime.UtcNow
        });
    }

    public Result Update(string name, Category? parent = null, decimal? markupPercent = null)
    {
        var valid = Validate(name, markupPercent);

        if (valid.IsFailure)
            return valid;

        if (this.Level == CategoryLevel.Department && parent is not null)
            return Result.Fail("Um departamento não pode ficar dentro de outro nível.");

        if (this.Level == CategoryLevel.Section && parent?.Level != CategoryLevel.Department)
            return Result.Fail("Uma seção deve ficar dentro de um departamento.");

        if (this.Level == CategoryLevel.Category && parent?.Level != CategoryLevel.Section)
            return Result.Fail("Uma categoria deve ficar dentro de uma seção.");

        this.Name = name.Trim();
        this.ParentCategoryId = parent?.Id;
        this.MarkupPercent = markupPercent;
        this.UpdatedAt = DateTime.UtcNow;
        return Result.Ok();
    }

    private static Result Validate(string name, decimal? markupPercent)
        => string.IsNullOrWhiteSpace(name) || name.Trim().Length > NameMaxLength
            ? Result.Fail($"O nome deve ter entre 1 e {NameMaxLength} caracteres.")
            : PriceMath.ValidateMarkup(markupPercent);
}
