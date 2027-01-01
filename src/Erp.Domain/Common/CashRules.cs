using Erp.Domain.Entities;

namespace Erp.Domain.Common;

/// <summary>Como o caixa de uma loja se comporta, depois de aplicadas a opção geral e a exceção da loja.</summary>
public sealed record CashRules(bool AskOpeningCash, bool CountCashOnClose)
{
    /// <summary>Loja pequena: nada de contagem até alguém ligar.</summary>
    public static readonly CashRules Default = new(false, false);

    public static CashRules Resolve(SystemOptions? general, SystemOptions? store) => new(
        store?.AskOpeningCash ?? general?.AskOpeningCash ?? Default.AskOpeningCash,
        store?.CountCashOnClose ?? general?.CountCashOnClose ?? Default.CountCashOnClose);
}
