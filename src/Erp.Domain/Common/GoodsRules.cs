using Erp.Domain.Entities;

namespace Erp.Domain.Common;

/// <summary>Como a entrada de mercadoria de uma loja se comporta.</summary>
public static class GoodsRules
{
    /// <summary>Toda nota é contada antes de entrar no estoque até alguém desligar.</summary>
    public const bool CheckByDefault = true;

    public static bool CheckGoods(SystemOptions? general, SystemOptions? store)
        => store?.CheckGoods ?? general?.CheckGoods ?? CheckByDefault;
}
