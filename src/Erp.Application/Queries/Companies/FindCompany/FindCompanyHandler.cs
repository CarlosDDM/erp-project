using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Companies.FindCompany;

public sealed class FindCompanyHandler : IRequestHandler<FindCompanyQuery, Result<CompanyResponse>>
{
    private readonly ICompanyRepository _repository;
    private readonly ILogger<FindCompanyHandler> _logger;

    public FindCompanyHandler(ICompanyRepository repository, ILogger<FindCompanyHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<CompanyResponse>> Handle(FindCompanyQuery query, CancellationToken ct)
    {
        _logger.LogInformation("Buscando empresa: {CompanyId}", query.Id);

        var company = await _repository.FirstOrDefaultAsync(query.Id, ct);

        if (company is null)
        {
            _logger.LogWarning("Empresa {CompanyId} não encontrada.", query.Id);
            return Result<CompanyResponse>.Fail("Empresa não encontrada.", ErrorType.NotFound);
        }

        return Result<CompanyResponse>.Ok(CompanyResponse.From(company));
    }
}
