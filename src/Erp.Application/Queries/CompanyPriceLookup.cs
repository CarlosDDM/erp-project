using Microsoft.Extensions.Logging;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;
using CompanyEntity = Erp.Domain.Entities.Company;

namespace Erp.Application.Queries;

public static class CompanyPriceLookup
{
    public const string CompanyNotFound = "Empresa não encontrada.";
    public const string CompanyDisabled = "A empresa está desabilitada.";

    internal static async Task<Result<CompanyEntity>> FindActiveCompanyAsync(
        this ICompanyRepository repository, int companyId, ILogger logger, CancellationToken ct)
    {
        var company = await repository.FirstOrDefaultAsync(companyId, ct);

        if (company is null)
        {
            logger.LogWarning("Empresa não encontrada. CompanyId: {CompanyId}", companyId);
            return Result<CompanyEntity>.Fail(CompanyNotFound);
        }

        if (company.IsDisabled)
        {
            logger.LogWarning("Empresa desabilitada. CompanyId: {CompanyId}", companyId);
            return Result<CompanyEntity>.Fail(CompanyDisabled);
        }

        return Result<CompanyEntity>.Ok(company);
    }
}
