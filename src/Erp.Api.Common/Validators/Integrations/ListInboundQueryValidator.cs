using FluentValidation;
using Erp.Application.Integrations;

namespace Erp.Api.Common.Validators.Integrations;

public sealed class ListInboundQueryValidator : PagedQueryValidator<ListInboundQuery>
{
    public ListInboundQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum().WithMessage("Situação inválida.");
        RuleFor(x => x.Search).MaximumLength(60).WithMessage("A busca deve ter no máximo 60 caracteres.");
    }
}
