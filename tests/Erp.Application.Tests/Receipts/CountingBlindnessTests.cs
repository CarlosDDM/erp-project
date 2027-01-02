using System.Collections;
using System.Reflection;
using Erp.Application.DTOs.Responses;

namespace Erp.Application.Tests.Receipts;

/// <summary>Percorre os tipos que a conferência devolve: nenhum campo pode falar do que a nota espera.</summary>
public sealed class CountingBlindnessTests
{
    private static readonly string[] Forbidden =
        ["expected", "price", "cost", "total", "amount", "diff", "diverg", "missing", "charge", "freight", "tax",
            "discount", "onnote", "ordered", "quantity", "status", "version", "item" + "count"];

    private static IEnumerable<string> Fields(Type type, HashSet<Type> seen)
    {
        if (type.IsGenericType && typeof(IEnumerable).IsAssignableFrom(type))
            type = type.GetGenericArguments()[0];

        type = Nullable.GetUnderlyingType(type) ?? type;

        if (type.Namespace?.StartsWith("Erp.") != true || type.IsEnum || !seen.Add(type))
            yield break;

        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            yield return $"{type.Name}.{property.Name}";

            foreach (var inner in Fields(property.PropertyType, seen))
                yield return inner;
        }
    }

    [Theory]
    [InlineData(typeof(CountingNoteResponse))]
    [InlineData(typeof(CountingResponse))]
    [InlineData(typeof(CountingReadResponse))]
    [InlineData(typeof(CountingProductResponse))]
    public void NenhumCampoDaConferenciaFalaDaNota(Type response)
    {
        var fields = Fields(response, []).ToList();

        Assert.NotEmpty(fields);
        Assert.All(fields, field => Assert.DoesNotContain(Forbidden,
            word => field.Split('.')[1].Contains(word, StringComparison.OrdinalIgnoreCase)));
    }
}
