using Erp.Domain.Common;
using Erp.Domain.Entities;

namespace Erp.Application.DTOs.Responses;

/// <summary>O que foi escolhido em uma linha; nulo herda.</summary>
public sealed record OptionChoicesResponse(bool? AskOpeningCash, bool? CountCashOnClose, bool? CheckGoods)
{
    public static OptionChoicesResponse From(SystemOptions? options)
        => new(options?.AskOpeningCash, options?.CountCashOnClose, options?.CheckGoods);
}

/// <summary>Os valores que valem para o sistema ou para uma loja.</summary>
public sealed record RulesResponse(bool AskOpeningCash, bool CountCashOnClose, bool CheckGoods)
{
    public static RulesResponse From(CashRules cash, bool checkGoods)
        => new(cash.AskOpeningCash, cash.CountCashOnClose, checkGoods);
}

public sealed record CashRulesResponse(bool AskOpeningCash, bool CountCashOnClose)
{
    public static CashRulesResponse From(CashRules rules) => new(rules.AskOpeningCash, rules.CountCashOnClose);
}

/// <summary>De onde vem cada valor: o padrão do sistema, o escolhido para todas as lojas e a exceção da loja.</summary>
public sealed record OptionsResponse(
    RulesResponse Defaults,
    OptionChoicesResponse General,
    OptionChoicesResponse? Store,
    RulesResponse Effective)
{
    public static OptionsResponse From(SystemOptions? general, SystemOptions? store, int? companyId) => new(
        RulesResponse.From(CashRules.Default, GoodsRules.CheckByDefault),
        OptionChoicesResponse.From(general),
        companyId is null ? null : OptionChoicesResponse.From(store),
        RulesResponse.From(CashRules.Resolve(general, store), GoodsRules.CheckGoods(general, store)));
}
