using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Companies.FindAllCompany;

public sealed class FindAllCompanyHandler : IRequestHandler<FindAllCompanyQuery, Result<PaginationResponse<CompanyResponse>>>
{
    private readonly ICompanyRepository _repository;
    private readonly ILogger<FindAllCompanyHandler> _logger;

    public FindAllCompanyHandler(ICompanyRepository repository, ILogger<FindAllCompanyHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<PaginationResponse<CompanyResponse>>> Handle(FindAllCompanyQuery query, CancellationToken ct)
    {
        _logger.LogInformation("Listando empresas. Página: {PageNumber}, Tamanho da página: {PageSize}", query.Page, query.PageSize);

        var result = await _repository.ListAllAsync(
            query.Page, query.PageSize, query.Type, query.ParentCompanyId, query.IncludeDisabled, ct);

        var items = result.Items.Select(CompanyResponse.From).ToList();

        return Result<PaginationResponse<CompanyResponse>>.Ok(
            new PaginationResponse<CompanyResponse>(items, result.Page, result.PageSize, result.TotalCount));
    }
}
