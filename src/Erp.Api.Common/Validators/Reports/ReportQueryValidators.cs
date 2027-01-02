using FluentValidation;
using Erp.Application.DTOs.Requests;
using Erp.Application.Queries.Reports.AbcReport;
using Erp.Application.Queries.Reports.InventoryReport;
using Erp.Application.Queries.Reports.SalesReport;
using Erp.Domain.Enums;

namespace Erp.Api.Common.Validators.Reports;

public sealed class SalesReportFilterValidator : AbstractValidator<SalesReportFilter>
{
    public SalesReportFilterValidator()
    {
        RuleFor(x => x.To)
            .GreaterThanOrEqualTo(x => x.From)
            .When(x => x.From is not null && x.To is not null)
            .WithMessage("A data final não pode ser anterior à inicial.");

        RuleFor(x => x.To)
            .LessThan(DateOnly.MaxValue).WithMessage("A data final é inválida.");

        RuleFor(x => x.From)
            .GreaterThan(DateOnly.MinValue).WithMessage("A data inicial é inválida.");
    }
}

public sealed class SalesReportQueryValidator : AbstractValidator<SalesReportQuery>
{
    public SalesReportQueryValidator()
    {
        RuleFor(x => x.GroupBy).IsInEnum().WithMessage("Agrupamento inválido.");
        RuleFor(x => x.Filter).SetValidator(new SalesReportFilterValidator());
    }
}

public sealed class AbcReportQueryValidator : AbstractValidator<AbcReportQuery>
{
    public AbcReportQueryValidator()
    {
        RuleFor(x => x.Metric).IsInEnum().WithMessage("Métrica inválida.");

        RuleFor(x => x.GroupBy)
            .IsInEnum().WithMessage("Agrupamento inválido.")
            .Must(g => g is not (SalesGroupBy.Day or SalesGroupBy.Month)).WithMessage("A curva ABC não se aplica a períodos.");

        RuleFor(x => x.LimitA)
            .GreaterThan(0).WithMessage("O limite da classe A deve ser maior que zero.")
            .LessThan(x => x.LimitB).WithMessage("O limite da classe A deve ser menor que o da classe B.");

        RuleFor(x => x.LimitB).LessThanOrEqualTo(100).WithMessage("O limite da classe B não pode passar de 100.");
        RuleFor(x => x.Filter).SetValidator(new SalesReportFilterValidator());
    }
}

public sealed class InventoryReportQueryValidator : AbstractValidator<InventoryReportQuery>
{
    public InventoryReportQueryValidator()
    {
        RuleFor(x => x.GroupBy).IsInEnum().WithMessage("Agrupamento inválido.");

        RuleFor(x => x.MonthlyRatePercent)
            .InclusiveBetween(0, 100).WithMessage("A taxa mensal deve ficar entre 0 e 100%.");
    }
}
