using FluentValidation;
using Erp.Application.Commands.Products.SetProductBlock;
using Erp.Domain.Entities;

namespace Erp.Api.Common.Validators.Products;

public sealed class SetProductBlockCommandValidator : AbstractValidator<SetProductBlockCommand>
{
    public SetProductBlockCommandValidator()
    {
        RuleFor(x => x.ProductId)
            .GreaterThan(0).WithMessage("O Id do produto não pode ser zerado ou negativo.");

        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Tipo de bloqueio inválido.");

        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("Informe quem está bloqueando.");

        RuleFor(x => x.Reason)
            .MaximumLength(ProductBlock.ReasonMaxLength)
            .WithMessage($"O motivo deve ter no máximo {ProductBlock.ReasonMaxLength} caracteres.");

        RuleForEach(x => x.CompanyIds)
            .GreaterThan(0).WithMessage("O Id da loja não pode ser zerado ou negativo.");

        RuleFor(x => x.CompanyIds)
            .Must(ids => ids is null || ids.Count == 0)
            .When(x => x.AllCompanies)
            .WithMessage("Bloqueie todas as lojas ou escolha quais, não as duas coisas.");
    }
}
