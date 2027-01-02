using FluentValidation;
using Erp.Application.DTOs.Requests;

namespace Erp.Api.Common.Validators;

public class PagedQueryValidator<T> : AbstractValidator<T> where T : PagedRequest
{
    public const int MaxPageSize = 100;
    public const int MaxPage = 1_000_000;

    public PagedQueryValidator()
    {
        RuleFor(x => x.Page)
                    .GreaterThanOrEqualTo(1).WithMessage("A página deve ser igual a 1 ou maior.")
                    .LessThanOrEqualTo(MaxPage).WithMessage($"A página deve ser no máximo {MaxPage}.");
        RuleFor(x => x.PageSize)
            .GreaterThanOrEqualTo(1).WithMessage("O tamanho da página deve ser de 1 ou maior.")
            .LessThanOrEqualTo(MaxPageSize).WithMessage($"O tamanho da página deve ser no máximo {MaxPageSize}.");
    }
}
