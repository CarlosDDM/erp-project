using Erp.Domain.Common;
using Erp.Domain.Entities;

namespace Erp.Application.DTOs.Responses;

/// <summary>O que foi escolhido em uma linha; nulo herda.</summary>
public sealed record OptionChoicesResponse(bool? AskOpeningCash, bool? CountCashOnClose)
{
    public static OptionChoicesResponse From(SystemOptions? options)
        => new(options?.AskOpeningCash, options?.CountCashOnClose);
}

public sealed record CashRulesResponse(bool AskOpeningCash, bool CountCashOnClose)
{
    public static CashRulesResponse From(CashRules rules) => new(rules.AskOpeningCash, rules.CountCashOnClose);
}

/// <summary>De onde vem cada valor: o padrão do sistema, o escolhido para todas as lojas e a exceção da loja.</summary>
public sealed record OptionsResponse(
    CashRulesResponse Defaults,
    OptionChoicesResponse General,
    OptionChoicesResponse? Store,
    CashRulesResponse Effective)
{
    public static OptionsResponse From(SystemOptions? general, SystemOptions? store, int? companyId) => new(
        CashRulesResponse.From(CashRules.Default),
        OptionChoicesResponse.From(general),
        companyId is null ? null : OptionChoicesResponse.From(store),
        CashRulesResponse.From(CashRules.Resolve(general, store)));
}
