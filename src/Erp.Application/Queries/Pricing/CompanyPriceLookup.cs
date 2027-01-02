using Microsoft.Extensions.Logging;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Pricing;

public static class CompanyPriceLookup
{
    public const string CompanyNotFound = "Empresa não encontrada.";
    public const string CompanyDisabled = "A empresa está inativa.";

    internal static async Task<Result<Company>> FindActiveCompanyAsync(
        this ICompanyRepository repository, int companyId, ILogger logger, CancellationToken ct)
    {
        var company = await repository.FirstOrDefaultAsync(companyId, ct);

        if (company is null)
        {
            logger.LogWarning("Empresa não encontrada. CompanyId: {CompanyId}", companyId);
            return Result<Company>.Fail(CompanyNotFound);
        }

        if (company.IsDisabled)
        {
            logger.LogWarning("Empresa desabilitada. CompanyId: {CompanyId}", companyId);
            return Result<Company>.Fail(CompanyDisabled);
        }

        return Result<Company>.Ok(company);
    }
}
