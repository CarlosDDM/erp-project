using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Options.SaveOptions;

/// <summary>CompanyId nulo grava a opção geral, que vale para todas as lojas.</summary>
public sealed record SaveOptionsCommand(int? CompanyId, bool? AskOpeningCash, bool? CountCashOnClose,
    bool? CheckGoods = null) : IRequest<Result<OptionsResponse>>;
