using Erp.Application.Interfaces;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Companies;

internal static class CompanyRules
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

    /// <summary>Uma filial exige uma matriz existente e ativa.</summary>
    public static async Task<Result> ValidateParentAsync(
        this ICompanyRepository repository, CompanyType type, int? parentCompanyId, CancellationToken ct)
    {
        if (type != CompanyType.Filial || parentCompanyId is not int parentId)
            return Result.Ok();

        var parent = await repository.FirstOrDefaultAsync(parentId, ct);

        return Company.ValidateParent(parent);
    }

    public static async Task<Result> ValidateCnpjAvailableAsync(
        this ICompanyRepository repository, string? cnpj, int? ignoreCompanyId, CancellationToken ct)
    {
        if (cnpj is not null && await repository.CnpjExistsAsync(cnpj, ignoreCompanyId, ct))
            return Result.Fail("Já existe uma empresa com este CNPJ.", ErrorType.Conflict);

        return Result.Ok();
    }
}
