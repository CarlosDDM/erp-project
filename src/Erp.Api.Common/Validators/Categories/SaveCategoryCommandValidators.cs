using FluentValidation;
using Erp.Application.Commands.Categories.CreateCategory;
using Erp.Application.Commands.Categories.UpdateCategory;
using Erp.Domain.Entities;

namespace Erp.Api.Common.Validators.Categories;

public sealed class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("O nome é obrigatório.")
            .MaximumLength(Category.NameMaxLength)
            .WithMessage($"O nome não pode exceder {Category.NameMaxLength} caracteres.");
    }
}

public sealed class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("O nome é obrigatório.")
            .MaximumLength(Category.NameMaxLength)
            .WithMessage($"O nome não pode exceder {Category.NameMaxLength} caracteres.");
    }
}
