using System.Globalization;
using System.Security.Cryptography;
using Erp.Application.Interfaces;

namespace Erp.Infra.Data.Security;

/// <summary>PBKDF2-SHA256 no formato autodescritivo <c>pbkdf2-sha256$v1$iterações$salt$chave</c> (Base64).</summary>
public sealed class PasswordHasher : IPasswordHasher
{
    private const string Algorithm = "pbkdf2-sha256";
    private const string Version = "v1";
    private const int Iterations = 600_000;
    private const int MaxIterations = 10_000_000;
    private const int SaltSize = 16;
    private const int KeySize = 32;

    public string Hash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Derive(password, salt, Iterations);

        return string.Join('$', Algorithm, Version, Iterations.ToString(CultureInfo.InvariantCulture),
            Convert.ToBase64String(salt), Convert.ToBase64String(key));
    }

    public bool Verify(string password, string hash)
    {
        if (password is null || hash is null)
            return false;

        var parts = hash.Split('$');

        if (parts.Length != 5 || parts[0] != Algorithm || parts[1] != Version)
            return false;

        // O limite superior impede que um valor adulterado trave a verificação.
        if (!int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var iterations)
            || iterations is < 1 or > MaxIterations)
            return false;

        var salt = new byte[SaltSize];
        var expected = new byte[KeySize];

        if (!Convert.TryFromBase64String(parts[3], salt, out var saltLength) || saltLength != SaltSize
            || !Convert.TryFromBase64String(parts[4], expected, out var keyLength) || keyLength != KeySize)
            return false;

        return CryptographicOperations.FixedTimeEquals(Derive(password, salt, iterations), expected);
    }

    private static byte[] Derive(string password, byte[] salt, int iterations)
        => Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, KeySize);
}
