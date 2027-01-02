using FluentValidation;
using Erp.Application.Queries.Products.FindProductByBarcode;

namespace Erp.Api.Common.Validators.Products;

public sealed class FindProductByBarcodeQueryValidator : AbstractValidator<FindProductByBarcodeQuery>
{

    public FindProductByBarcodeQueryValidator()
    {
        RuleFor(x => x.Barcode)
            .NotEmpty().WithMessage("O código de barras é obrigatório.")
            .Length(8, 20).WithMessage("O código de barras deve ter entre 8 e 20 caracteres.");
        RuleFor(x => x.CompanyId)
            .GreaterThan(0).WithMessage("O Id da empresa não pode ser zerado ou negativo.");
    }
}
