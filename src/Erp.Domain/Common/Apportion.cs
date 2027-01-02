namespace Erp.Domain.Common;

/// <summary>Divide um valor em centavos na proporção dos pesos, sem sobrar nem faltar um centavo.</summary>
public static class Apportion
{
    public static decimal[] ByWeight(decimal total, IReadOnlyList<decimal> weights)
    {
        var parts = new decimal[weights.Count];
        var sum = weights.Sum();

        if (total == 0 || sum <= 0)
            return parts;

        var cents = total * 100;
        var remainders = new (decimal Fraction, int Index)[weights.Count];
        var given = 0m;

        for (var i = 0; i < weights.Count; i++)
        {
            var exact = cents * weights[i] / sum;
            var whole = decimal.Floor(exact);
            parts[i] = whole;
            remainders[i] = (exact - whole, i);
            given += whole;
        }

        // Os centavos que sobraram vão para quem ficou mais perto do próximo; no empate, o primeiro.
        foreach (var (_, index) in remainders.OrderByDescending(r => r.Fraction).ThenBy(r => r.Index).Take((int)(cents - given)))
            parts[index]++;

        for (var i = 0; i < parts.Length; i++)
            parts[i] /= 100;

        return parts;
    }
}
