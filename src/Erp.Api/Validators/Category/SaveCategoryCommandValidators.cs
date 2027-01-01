using FluentValidation;
using Erp.Application.Commands.Categories.CreateCategory;
using Erp.Application.Commands.Categories.UpdateCategory;
using CategoryEntity = Erp.Domain.Entities.Category;

namespace Erp.Api.Validators.Category;

public sealed class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("O nome é obrigatório.")
            .MaximumLength(CategoryEntity.NameMaxLength)
            .WithMessage($"O nome não pode exceder {CategoryEntity.NameMaxLength} caracteres.");
    }
}

public sealed class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("O nome é obrigatório.")
            .MaximumLength(CategoryEntity.NameMaxLength)
            .WithMessage($"O nome não pode exceder {CategoryEntity.NameMaxLength} caracteres.");
    }
}
