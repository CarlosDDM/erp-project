using System.Security.Cryptography;
using System.Text;

namespace Erp.Application.Integrations;

/// <summary>Chave de um canal: <c>erp_{identificador público}_{segredo}</c>. Só o resumo dela é gravado.</summary>
public static class ChannelKeys
{
    private const string Prefix = "erp";

    public static string NewPublicId() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));

    public static (string Key, string Hash, string Hint) Create(string publicId)
    {
        var secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var key = $"{Prefix}_{publicId}_{secret}";

        return (key, Hash(key), key[^4..]);
    }

    /// <summary>O identificador público dentro da chave, para achar o canal; nulo se não tiver o formato.</summary>
    public static string? PublicIdOf(string? key)
    {
        var parts = (key ?? string.Empty).Split('_', 3);

        return parts is [Prefix, { Length: 32 } publicId, { Length: > 0 }] ? publicId : null;
    }

    /// <summary>Compara em tempo constante, sem dar pista de quantos caracteres bateram.</summary>
    public static bool Matches(string key, string hash)
        => CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Hash(key)), Encoding.ASCII.GetBytes(hash));

    private static string Hash(string key) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
}
