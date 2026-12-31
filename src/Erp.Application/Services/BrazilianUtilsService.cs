using Erp.Application.Interfaces;

namespace Erp.Application.Services;

public sealed class BrazilianUtilsService : IBrazilianUtils
{
    private const int CnpjLength = 14;
    private const int CnpjBaseLength = 12;

    private static readonly int[] FirstDigitWeights = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
    private static readonly int[] SecondDigitWeights = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

    /// <summary>
    /// Valida CNPJ numérico ou alfanumérico (IN RFB nº 2.229/2024).
    /// Os 12 primeiros caracteres podem ser letras (A-Z) ou dígitos; os 2 últimos (DV) são sempre dígitos.
    /// Aceita com ou sem máscara (XX.XXX.XXX/XXXX-XX).
    /// </summary>
    public bool Cnpj(string cnpj)
    {
        // Espaços só são aceitos nas pontas; quem recebe entrada livre normaliza antes de validar.
        if (string.IsNullOrWhiteSpace(cnpj) || cnpj.Trim().Any(char.IsWhiteSpace))
            return false;

        var normalized = NormalizeCnpj(cnpj);

        if (normalized.Length != CnpjLength)
            return false;

        for (var i = 0; i < CnpjBaseLength; i++)
        {
            if (!char.IsAsciiDigit(normalized[i]) && !char.IsAsciiLetterUpper(normalized[i]))
                return false;
        }

        if (!char.IsAsciiDigit(normalized[12]) || !char.IsAsciiDigit(normalized[13]))
            return false;

        if (normalized.All(c => c == normalized[0]))
            return false;

        var firstDigit = CalculateCheckDigit(normalized.AsSpan(0, CnpjBaseLength), FirstDigitWeights);
        var secondDigit = CalculateCheckDigit(normalized.AsSpan(0, CnpjBaseLength + 1), SecondDigitWeights);

        return normalized[12] - '0' == firstDigit && normalized[13] - '0' == secondDigit;
    }

    public string NormalizeCnpj(string cnpj) =>
        new(cnpj
            .Where(c => c is not ('.' or '/' or '-') && !char.IsWhiteSpace(c))
            .Select(char.ToUpperInvariant)
            .ToArray());

    private static int CalculateCheckDigit(ReadOnlySpan<char> value, int[] weights)
    {
        var sum = 0;

        for (var i = 0; i < value.Length; i++)
            sum += (value[i] - '0') * weights[i];

        var remainder = sum % 11;

        return remainder < 2 ? 0 : 11 - remainder;
    }
}
