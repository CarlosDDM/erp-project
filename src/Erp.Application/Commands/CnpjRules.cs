using Erp.Application.Interfaces;
using Erp.Domain.Common;

namespace Erp.Application.Commands;

internal static class CnpjRules
{
    /// <summary>Devolve o CNPJ normalizado e validado, ou null quando não informado.</summary>
    public static Result<string?> ParseCnpj(this IBrazilianUtils utils, string? cnpj)
    {
        if (string.IsNullOrWhiteSpace(cnpj))
            return Result<string?>.Ok(null);

        var normalized = utils.NormalizeCnpj(cnpj);

        return utils.Cnpj(normalized)
            ? Result<string?>.Ok(normalized)
            : Result<string?>.Fail("CNPJ inválido.");
    }

    /// <summary>Como <see cref="ParseCnpj"/>, mas o CNPJ é obrigatório.</summary>
    public static Result<string> ParseRequiredCnpj(this IBrazilianUtils utils, string? cnpj)
    {
        var parsed = utils.ParseCnpj(cnpj);

        if (parsed.IsFailure)
            return Result<string>.Fail(parsed.Error, parsed.ErrorType);

        return parsed.Value is null
            ? Result<string>.Fail("O CNPJ é obrigatório.")
            : Result<string>.Ok(parsed.Value);
    }
}
