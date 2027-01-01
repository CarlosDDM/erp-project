namespace Erp.Application.Integrations;

/// <summary>Limpeza do que vem de fora antes de gravar.</summary>
internal static class IncomingText
{
    public const decimal MaxMoney = 999_999_999.99m;
    public const decimal MaxQuantity = 999_999_999m;

    /// <summary>Sem caracteres de controle (o PostgreSQL recusa o nulo) e no tamanho da coluna; vazio vira nulo.</summary>
    public static string? Clean(string? text, int length)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var clean = new string(text.Where(c => !char.IsControl(c)).ToArray()).Trim();

        if (clean.Length > length)
            clean = clean[..(char.IsHighSurrogate(clean[length - 1]) ? length - 1 : length)];

        return clean.Length == 0 ? null : clean;
    }

    /// <summary>Cabe na coluna sem ser arredondado: gravar 10,555 como 10,56 mudaria o pedido.</summary>
    public static bool Fits(decimal value, int decimals, decimal max)
        => value >= -max && value <= max && decimal.Round(value, decimals) == value;
}
